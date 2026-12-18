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
    private const int FirstPage = 1;
    private const int FullCataloguePageSize = 100;

    public CountryRepositoryTests(PostgresFixture fixture)
    {
        _dbContext = fixture.CreateDbContext();
        _countryRepository = new CountryRepository(_dbContext);
     }

    public ValueTask DisposeAsync() => _dbContext.DisposeAsync();

    [Theory]
    [InlineData(1, 10, 10, 5)]
    [InlineData(5, 12, 2, 5)]
    [InlineData(6, 10, 0, 5)]
    [InlineData(1, 100, CatalogueCountryCount, 1)]
    [InlineData(int.MaxValue, 100, 0, 1)]
    public async Task GivenCountryCatalogueWhenPageRequestedThenReturnsExpectedPaginationAsync(int page, int pageSize, int expectedCountryCount, int expectedTotalPages)
    {
        var result = await _countryRepository.GetCountriesPageAsync(page, pageSize, NoCancellation);

        Assert.Equal(expectedCountryCount, result.Items.Count);
        Assert.Equal(CatalogueCountryCount, result.TotalCount);
        Assert.Equal(expectedTotalPages, result.TotalPages);
        Assert.Equal(page, result.Page);
        Assert.Equal(pageSize, result.PageSize);
    }

    [Fact]
    public async Task GivenImportedCountriesWhenReadThenPreservesAnnexDataAsync()
    {
        var data = (await _countryRepository.GetCountriesPageAsync(FirstPage, FullCataloguePageSize, NoCancellation)).Items;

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
        CountryCode[] countryCodes = [new(LowercaseFranceCountryCode), new(SpainCountryCode), new(UnknownCountryCode)];

        var result = await _countryRepository.FindExistingCountryCodesAsync(countryCodes, NoCancellation);

        Assert.Equal(new[] { SpainCountryCode, FranceCountryCode }, result.Select(x => x.Value).OrderBy(x => x));
    }
}
