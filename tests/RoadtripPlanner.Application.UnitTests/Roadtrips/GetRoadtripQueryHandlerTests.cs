using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Dto;
using RoadtripPlanner.Application.Roadtrips.Queries;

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
    public async Task GivenUserIdWhenRoadtripIsRequestedThenForwardsUserId()
    {
        var expected = new RoadtripDto([new(FranceCountryCode, 1)]);
        _roadtripRepository.Setup(x => x.GetRoadtripDtoAsync(DefaultUserId, NoCancellation)).ReturnsAsync(expected);
        Assert.Same(expected, await _getRoadtripHandler.HandleAsync(new(DefaultUserId), NoCancellation));
        _roadtripRepository.VerifyAll();
    }
}
