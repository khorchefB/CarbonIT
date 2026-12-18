using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Roadtrips.Queries;
using RoadtripPlanner.Domain.Roadtrips;
using static RoadtripPlanner.Application.UnitTests.Roadtrips.RoadtripTestData;

namespace RoadtripPlanner.Application.UnitTests.Roadtrips;

public sealed class GetRoadtripQueryHandlerTests
{
    private readonly Mock<IRoadtripRepository> _roadtripRepository = new();
    private readonly GetRoadtripQueryHandler _getRoadtripHandler;

    public GetRoadtripQueryHandlerTests()
    {
        _getRoadtripHandler = new(_roadtripRepository.Object);
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenRequestedThenReturnsOrderedCountriesAsync()
    {
        var roadtrip = CreateRoadtrip(FranceCountryCode, SpainCountryCode);
        _roadtripRepository.Setup(repository => repository.GetAsync(DefaultUserId, NoCancellation))
            .ReturnsAsync(roadtrip);

        var result = await _getRoadtripHandler.HandleAsync(new(DefaultUserId), NoCancellation);

        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, result.Countries.Select(country => country.CountryCode));
        Assert.Equal(new[] { 1, 2 }, result.Countries.Select(country => country.Position));
        _roadtripRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenUnknownUserWhenRoadtripRequestedThenReturnsEmptyCountriesAsync()
    {
        _roadtripRepository.Setup(repository => repository.GetAsync(DefaultUserId, NoCancellation))
            .ReturnsAsync((Roadtrip?)null);

        var result = await _getRoadtripHandler.HandleAsync(new(DefaultUserId), NoCancellation);

        Assert.Empty(result.Countries);
        _roadtripRepository.VerifyAll();
        _roadtripRepository.VerifyNoOtherCalls();
    }
}
