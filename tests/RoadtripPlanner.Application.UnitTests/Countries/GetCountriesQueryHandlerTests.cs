using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Dto;
using RoadtripPlanner.Application.Countries.Queries;
using RoadtripPlanner.Application.Exception;

namespace RoadtripPlanner.Application.UnitTests.Countries;

public sealed class GetCountriesQueryHandlerTests
{
    private readonly Mock<ICountryRepository> _countryRepository = new(MockBehavior.Strict);
    private readonly GetCountriesQueryHandler _getCountriesHandler;

    public GetCountriesQueryHandlerTests()
    {
        _getCountriesHandler = new(_countryRepository.Object);
    }

    [Theory] [InlineData(0, 10)] [InlineData(-1, 10)] [InlineData(1, 0)] [InlineData(1, 101)]
    public async Task GetCountries_InvalidPagination_DoesNotCallRepository(int page, int size)
    {
        await Assert.ThrowsAsync<InvalidPaginationException>(async () => await _getCountriesHandler.HandleAsync(new(page, size), NoCancellation));
        _countryRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCountries_ForwardsPaginationAndCancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var expected = new PaginatedResultDto<CountryDto>([], 2, 10, CatalogueCountryCount);
        _countryRepository.Setup(x => x.GetCountriesPageAsync(2, 10, cancellationTokenSource.Token)).ReturnsAsync(expected);
        var result = await _getCountriesHandler.HandleAsync(new(2, 10), cancellationTokenSource.Token);
        Assert.Same(expected, result);
        _countryRepository.VerifyAll();
    }
}
