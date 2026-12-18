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
        var roadtrip = await ReadRoadtripAsync(_userId);

        Assert.Null(roadtrip);
        await using var dbContext = _fixture.CreateDbContext();
        Assert.False(await dbContext.Roadtrips.AnyAsync(entity => entity.UserId == _userId));
    }

    [Fact]
    public async Task GivenNewRoadtripWhenSavedThenOrderIsPersistedAsync()
    {
        var roadtrip = CreateRoadtrip(_userId, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        await SaveRoadtripAsync(roadtrip);

        var savedRoadtrip = Assert.IsType<Roadtrip>(await ReadRoadtripAsync(_userId));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode, ItalyCountryCode }, GetCountryCodes(savedRoadtrip));
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenReorderedAndCountryRemovedThenPositionsRemainContinuousAsync()
    {
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode, ItalyCountryCode);
        await using (var dbContext = _fixture.CreateDbContext())
        {
            var (roadtripRepository, roadtrip) = await LoadRoadtripAsync(dbContext, _userId);

            roadtrip.ReplaceCountries([new(ItalyCountryCode), new(FranceCountryCode), new(PortugalCountryCode)]);
            await roadtripRepository.SaveAsync(roadtrip, NoCancellation);
            var updatedRoadTrip = (await roadtripRepository.GetAsync(_userId, NoCancellation))!;
            updatedRoadTrip.RemoveCountry(new(FranceCountryCode));
            await roadtripRepository.SaveAsync(updatedRoadTrip, NoCancellation);
        }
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
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        await SaveRoadtripAsync(CreateRoadtrip(_userId));

        var roadtrip = Assert.IsType<Roadtrip>(await ReadRoadtripAsync(_userId));
        Assert.Empty(roadtrip.Countries);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenInvalidCountrySavedThenCountriesAreRestoredAsync()
    {
        await PrepareRoadtripAsync(FranceCountryCode, SpainCountryCode);
        var invalidRoadtrip = CreateRoadtrip(_userId, GermanyCountryCode, UnknownCountryCode);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveRoadtripAsync(invalidRoadtrip));
        
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        var roadtrip = (await ReadRoadtripAsync(_userId))!;
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetCountryCodes(roadtrip));
    }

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
