using Microsoft.EntityFrameworkCore;
using Npgsql;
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
        var roadtrip = await ReadRoadtripAsync(_userId);

        // Then
        Assert.Null(roadtrip);
        await using var dbContext = _fixture.CreateDbContext();
        Assert.False(await dbContext.Roadtrips.AnyAsync(entity => entity.UserId == _userId));
    }

    [Fact]
    public async Task GivenNewRoadtripWhenSavedThenOrderIsPersistedAsync()
    {
        // Given
        var roadtrip = CreateRoadtrip(_userId, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        // When
        await SaveRoadtripAsync(roadtrip);

        // Then
        var savedRoadtrip = Assert.IsType<Roadtrip>(await ReadRoadtripAsync(_userId));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode, ItalyCountryCode }, GetCountryCodes(savedRoadtrip));
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenReorderedAndCountryRemovedThenPositionsRemainContinuousAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode, ItalyCountryCode);
        await using (var dbContext = _fixture.CreateDbContext())
        {
            var (roadtripRepository, roadtrip) = await LoadRoadtripAsync(dbContext, _userId);

            // When
            roadtrip.ReplaceCountries([new(ItalyCountryCode), new(FranceCountryCode), new(PortugalCountryCode)]);
            await roadtripRepository.SaveAsync(roadtrip, NoCancellation);
            // Same scoped context, another write: no stale tracked children.
            var next = (await roadtripRepository.GetAsync(_userId, NoCancellation))!;
            next.RemoveCountry(new(FranceCountryCode));
            await roadtripRepository.SaveAsync(next, NoCancellation);
        }
        // Then
        await using var verificationDbContext = _fixture.CreateDbContext();
        var countries = await verificationDbContext.RoadtripCountries
            .AsNoTracking()
            .Where(country => country.UserId == _userId)
            .OrderBy(country => country.Position)
            .ToListAsync(NoCancellation);

        Assert.Equal(new[] { ItalyCountryCode, PortugalCountryCode }, countries.Select(country => country.CountryCode));
        Assert.Equal(new[] { 1, 2 }, countries.Select(country => country.Position));
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenCountriesClearedThenRoadtripRemainsWithoutCountriesAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        // When
        await SaveRoadtripAsync(CreateRoadtrip(_userId));

        // Then
        var roadtrip = Assert.IsType<Roadtrip>(await ReadRoadtripAsync(_userId));
        Assert.Empty(roadtrip.Countries);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenInvalidCountrySavedThenCountriesAreRestoredAsync()
    {
        // Given
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        var invalidRoadtrip = CreateRoadtrip(_userId, GermanyCountryCode, UnknownCountryCode);

        // When
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveRoadtripAsync(invalidRoadtrip));
        // Then
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        var roadtrip = (await ReadRoadtripAsync(_userId))!;
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetCountryCodes(roadtrip));
    }

    [Fact]
    public async Task GivenNewRoadtripWhenInvalidCountrySavedThenNoRoadtripIsCreatedAsync()
    {
        // Given: a new user without a persisted roadtrip
        // When
        await Assert.ThrowsAsync<DbUpdateException>(() => SaveRoadtripAsync(CreateRoadtrip(_userId, UnknownCountryCode)));

        // Then
        Assert.Null(await ReadRoadtripAsync(_userId));
    }

    // Test setup and persistence helpers
    private static Roadtrip CreateRoadtrip(string userId, params string[] countryCodes)
    {
        var roadtrip = new Roadtrip(userId);
        roadtrip.ReplaceCountries(countryCodes.Select(countryCode => new CountryCode(countryCode)));
        return roadtrip;
    }
    private async Task SaveRoadtripAsync(Roadtrip roadtrip)
    {
        await using var dbContext = _fixture.CreateDbContext();
        await new RoadtripRepository(dbContext).SaveAsync(roadtrip, NoCancellation);
    }
    private async Task<Roadtrip?> ReadRoadtripAsync(string userId)
    {
        await using var dbContext = _fixture.CreateDbContext();
        return await new RoadtripRepository(dbContext).GetAsync(userId, NoCancellation);
    }
    private static string[] GetCountryCodes(Roadtrip roadtrip) => roadtrip.Countries.Select(c => c.Value).ToArray();

    private Task PrepareRoadtripAsync(params string[] countryCodes)
        => SaveRoadtripAsync(CreateRoadtrip(_userId, countryCodes));

    private static async Task<(RoadtripRepository RoadtripRepository, Roadtrip Roadtrip)> LoadRoadtripAsync(
        RoadtripDbContext dbContext, string userId)
    {
        var roadtripRepository = new RoadtripRepository(dbContext);
        var roadtrip = (await roadtripRepository.GetAsync(userId, NoCancellation))!;
        return (roadtripRepository, roadtrip);
    }

}
