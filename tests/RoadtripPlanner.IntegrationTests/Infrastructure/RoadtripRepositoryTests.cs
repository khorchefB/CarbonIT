using Microsoft.EntityFrameworkCore;
using Npgsql;
using RoadtripPlanner.Application.Abstractions;
using RoadtripPlanner.Application.Exception;
using RoadtripPlanner.Application.Dto;
using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;
using RoadtripPlanner.Infrastructure.Persistence.Repositories;
using RoadtripPlanner.Infrastructure.Persistence;
using RoadtripPlanner.IntegrationTests.Support;

namespace RoadtripPlanner.IntegrationTests.Infrastructure;

[Collection(PostgreSqlCollection.Name)]
public sealed class RoadtripRepositoryTests(PostgresFixture fixture)
{
    private readonly PostgresFixture _fixture = fixture;
    private readonly string _userId = PostgresFixture.NewUser();

    [Fact]
    public async Task GivenUnknownUserWhenRoadtripReadThenNoneIsCreatedAsync()
    {
        // Given: a new user without a persisted roadtrip
        // When
        var snapshot = await ReadRoadtripAsync(_userId);

        // Then
        Assert.Null(snapshot);
        await using var dbContext = _fixture.CreateDbContext();
        Assert.False(await dbContext.Roadtrips.AnyAsync(roadtrip => roadtrip.UserId == _userId));
        Assert.Empty((await ReadRoadtripDtoAsync(_userId)).Countries);
    }

    [Fact]
    public async Task GivenNewRoadtripWhenSavedThenOrderAndVersionArePersistedAsync()
    {
        // Given
        var roadtrip = CreateRoadtrip(_userId, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        // When
        await SaveRoadtripAsync(roadtrip, null);

        // Then
        var snapshot = Assert.IsType<RoadtripSnapshot>(await ReadRoadtripAsync(_userId));
        Assert.Equal(1L, snapshot.Version);
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode, ItalyCountryCode }, GetCountryCodes(snapshot));
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenReorderedAndCountryRemovedThenPositionsRemainContinuousAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode, ItalyCountryCode);
        await using (var dbContext = _fixture.CreateDbContext())
        {
            var (roadtripRepository, snapshot) = await LoadRoadtripAsync(dbContext, _userId);

            // When
            snapshot.Roadtrip.ReplaceCountries([new(ItalyCountryCode), new(FranceCountryCode), new(PortugalCountryCode)]);
            await roadtripRepository.SaveAsync(snapshot.Roadtrip, snapshot.Version, NoCancellation);
            // Same scoped context, another write: no stale tracked children.
            var next = (await roadtripRepository.GetAsync(_userId, NoCancellation))!;
            next.Roadtrip.RemoveCountry(new(FranceCountryCode));
            await roadtripRepository.SaveAsync(next.Roadtrip, next.Version, NoCancellation);
        }
        // Then
        var model = await ReadRoadtripDtoAsync(_userId);
        Assert.Equal(new[] { ItalyCountryCode, PortugalCountryCode }, model.Countries.Select(x => x.CountryCode));
        Assert.Equal(new[] { 1, 2 }, model.Countries.Select(x => x.Position));
        Assert.Equal(3L, (await ReadRoadtripAsync(_userId))!.Version);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenCountriesClearedThenRoadtripRemainsWithoutCountriesAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        // When
        await SaveRoadtripAsync(CreateRoadtrip(_userId), 1);

        // Then
        var snapshot = Assert.IsType<RoadtripSnapshot>(await ReadRoadtripAsync(_userId));
        Assert.Empty(snapshot.Roadtrip.Countries);
        Assert.Equal(2L, snapshot.Version);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenInvalidCountrySavedThenCountriesAndVersionAreRestoredAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        var invalidRoadtrip = CreateRoadtrip(_userId, GermanyCountryCode, UnknownCountryCode);

        // When
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveRoadtripAsync(invalidRoadtrip, 1));
        // Then
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        var snapshot = (await ReadRoadtripAsync(_userId))!;
        Assert.Equal(1L, snapshot.Version);
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetCountryCodes(snapshot));
    }

    [Fact]
    public async Task GivenNewRoadtripWhenInvalidCountrySavedThenNoRoadtripIsCreatedAsync()
    {
        // Given: a new user without a persisted roadtrip
        // When
        await Assert.ThrowsAsync<DbUpdateException>(() => SaveRoadtripAsync(CreateRoadtrip(_userId, UnknownCountryCode), null));

        // Then
        Assert.Null(await ReadRoadtripAsync(_userId));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GivenSameExpectedVersionWhenTwoRoadtripsSavedConcurrentlyThenOnlyOneSucceedsAsync(bool firstCreation)
    {
        // Given
        if (!firstCreation)
            await PrepareRoadtripAsync(FranceCountryCode);
        long? expectedVersion = firstCreation ? null : 1;

        // When
        var results = await WriteRoadtripsConcurrentlyAsync(_userId, expectedVersion);

        // Then
        Assert.Single(results, x => x);
        var snapshot = (await ReadRoadtripAsync(_userId))!;
        Assert.Equal(firstCreation ? 1L : 2L, snapshot.Version);
        Assert.Equal(results[0] ? SpainCountryCode : ItalyCountryCode, Assert.Single(snapshot.Roadtrip.Countries).Value);
    }

    // Test setup and persistence helpers
    private static Roadtrip CreateRoadtrip(string userId, params string[] countryCodes)
    {
        var roadtrip = new Roadtrip(userId);
        roadtrip.ReplaceCountries(countryCodes.Select(countryCode => new CountryCode(countryCode)));
        return roadtrip;
    }
    private async Task SaveRoadtripAsync(Roadtrip roadtrip, long? expectedVersion)
    {
        await using var dbContext = _fixture.CreateDbContext();
        await new RoadtripRepository(dbContext).SaveAsync(roadtrip, expectedVersion, NoCancellation);
    }
    private async Task<RoadtripSnapshot?> ReadRoadtripAsync(string userId)
    {
        await using var dbContext = _fixture.CreateDbContext();
        return await new RoadtripRepository(dbContext).GetAsync(userId, NoCancellation);
    }
    private static string[] GetCountryCodes(RoadtripSnapshot snapshot) => snapshot.Roadtrip.Countries.Select(c => c.Value).ToArray();

    private Task PrepareRoadtripAsync(params string[] countryCodes)
        => SaveRoadtripAsync(CreateRoadtrip(_userId, countryCodes), null);

    private async Task<bool[]> WriteRoadtripsConcurrentlyAsync(string userId, long? expectedVersion)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<bool> WriteRoadtripAsync(string countryCode)
        {
            await using var dbContext = _fixture.CreateDbContext();
            var roadtripRepository = new RoadtripRepository(dbContext);
            await gate.Task;
            try
            {
                await roadtripRepository.SaveAsync(CreateRoadtrip(userId, countryCode), expectedVersion, NoCancellation);
                return true;
            }
            catch (RoadtripConcurrencyException) { return false; }
        }
        var firstWrite = WriteRoadtripAsync(SpainCountryCode);
        var secondWrite = WriteRoadtripAsync(ItalyCountryCode);
        gate.SetResult();
        return await Task.WhenAll(firstWrite, secondWrite);
    }

    private static async Task<(RoadtripRepository RoadtripRepository, RoadtripSnapshot Snapshot)> LoadRoadtripAsync(
        RoadtripDbContext dbContext, string userId)
    {
        var roadtripRepository = new RoadtripRepository(dbContext);
        var snapshot = (await roadtripRepository.GetAsync(userId, NoCancellation))!;
        return (roadtripRepository, snapshot);
    }

    private async Task<RoadtripDto> ReadRoadtripDtoAsync(string userId)
    {
        await using var dbContext = _fixture.CreateDbContext();
        return await new RoadtripRepository(dbContext).GetRoadtripDtoAsync(userId, NoCancellation);
    }

}
