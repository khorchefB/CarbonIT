using Microsoft.EntityFrameworkCore;
using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Infrastructure.Persistence.Repositories;
using RoadtripPlanner.Infrastructure.Persistence;
using RoadtripPlanner.Infrastructure.Seeding;
using RoadtripPlanner.IntegrationTests.Support;

namespace RoadtripPlanner.IntegrationTests.Infrastructure;

[Collection(PostgreSqlCollection.Name)]
public sealed class CountryRepositoryTests : IAsyncDisposable
{
    private readonly RoadtripDbContext _dbContext;
    private readonly CountryRepository _countryRepository;
    private readonly CountriesSeeder _seeder;
    private const int FirstPage = 1;
    private const int DefaultPageSize = 10;
    private const int FullCataloguePageSize = 100;

    public CountryRepositoryTests(PostgresFixture fixture)
    {
        _dbContext = fixture.CreateDbContext();
        _countryRepository = new CountryRepository(_dbContext);
        _seeder = new CountriesSeeder(_dbContext);
    }

    public ValueTask DisposeAsync() => _dbContext.DisposeAsync();

    [Fact]
    public async Task GivenMigratedDatabaseWhenSchemaCheckedThenNoChangesArePendingAsync()
    {
        // Given: the database initialized by the fixture
        // When
        var appliedMigrations = await _dbContext.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken);
        var pendingMigrations = await _dbContext.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);
        var hasPendingModelChanges = _dbContext.Database.HasPendingModelChanges();

        // Then
        Assert.Contains("20261214000100_InitialCreate", appliedMigrations);
        Assert.Empty(pendingMigrations);
        Assert.False(hasPendingModelChanges);
    }

    [Fact]
    public async Task GivenInitializedCatalogueWhenSeededTwiceThenCountriesRemainUniqueAsync()
    {
        // Given: the catalogue initialized by the fixture
        // When
        await _seeder.SeedAsync(TestContext.Current.CancellationToken);
        await _seeder.SeedAsync(TestContext.Current.CancellationToken);

        // Then
        Assert.Equal(CatalogueCountryCount, await _dbContext.Countries.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(CatalogueCountryCount, await _dbContext.Countries.Select(x => x.CountryCode).Distinct().CountAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(1, 10, 10, 5)]
    [InlineData(5, 12, 2, 5)]
    [InlineData(6, 10, 0, 5)]
    [InlineData(1, 100, CatalogueCountryCount, 1)]
    [InlineData(int.MaxValue, 100, 0, 1)]
    public async Task GivenCountryCatalogueWhenPageRequestedThenReturnsExpectedPaginationAsync(int page, int pageSize, int expectedCountryCount, int expectedTotalPages)
    {
        // Given: the seeded country catalogue
        // When
        var result = await _countryRepository.GetCountriesPageAsync(page, pageSize, NoCancellation);

        // Then
        Assert.Equal(expectedCountryCount, result.Items.Count);
        Assert.Equal(CatalogueCountryCount, result.TotalCount);
        Assert.Equal(expectedTotalPages, result.TotalPages);
        Assert.Equal(page, result.Page);
        Assert.Equal(pageSize, result.PageSize);
    }

    [Fact]
    public async Task GivenCountryCatalogueWhenReadPageByPageThenNoCountriesAreMissingOrDuplicatedAsync()
    {
        // Given: the seeded country catalogue
        // When
        var all = await _countryRepository.GetCountriesPageAsync(FirstPage, FullCataloguePageSize, NoCancellation);
        var paged = await ReadAllCountryCodesByPageAsync();

        // Then
        Assert.Equal(all.Items.Select(x => x.CountryCode), paged);
        Assert.Equal(CatalogueCountryCount, paged.Distinct().Count());
    }

    [Fact]
    public async Task GivenImportedCountriesWhenReadThenPreservesAnnexDataAsync()
    {
        // Given: the countries imported from the annex
        // When
        var data = (await _countryRepository.GetCountriesPageAsync(FirstPage, FullCataloguePageSize, NoCancellation)).Items;

        // Then
        var france = Assert.Single(data, x => x.CountryCode == FranceCountryCode);
        Assert.Equal("France", france.CommonName);
        Assert.Equal(69081996L, france.Population);
        Assert.Equal("https://flagcdn.com/w320/fr.png", france.FlagUrl);
        Assert.Equal(new[] { "Pretoria", "Bloemfontein", "Cape Town" }, Assert.Single(data, x => x.CountryCode == SouthAfricaCountryCode).Capitals);
        Assert.Empty(Assert.Single(data, x => x.CountryCode == AntarcticaCountryCode).Capitals);
        Assert.Equal("Brasília", Assert.Single(Assert.Single(data, x => x.CountryCode == BrazilCountryCode).Capitals));
    }

    [Fact]
    public async Task GivenKnownAndUnknownCountryCodesWhenSearchedThenReturnsOnlyKnownCodesAsync()
    {
        // Given
        CountryCode[] countryCodes = [new(LowercaseFranceCountryCode), new(SpainCountryCode), new(UnknownCountryCode)];

        // When
        var result = await _countryRepository.FindExistingCountryCodesAsync(countryCodes, NoCancellation);

        // Then
        Assert.Equal(new[] { SpainCountryCode, FranceCountryCode }, result.Select(x => x.Value).OrderBy(x => x));
    }

    private async Task<IReadOnlyList<string>> ReadAllCountryCodesByPageAsync()
    {
        var paged = new List<string>();
        for (var page = FirstPage; page <= CatalogueCountryCount / DefaultPageSize; page++)
        {
            var result = await _countryRepository.GetCountriesPageAsync(page, DefaultPageSize, NoCancellation);
            paged.AddRange(result.Items.Select(x => x.CountryCode));
        }
        return paged;
    }
}
