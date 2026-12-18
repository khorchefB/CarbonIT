using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Roadtrips.Commands;
using RoadtripPlanner.Domain.Roadtrips;
using static RoadtripPlanner.Application.UnitTests.Roadtrips.RoadtripTestData;

namespace RoadtripPlanner.Application.UnitTests.Roadtrips;

public sealed class RemoveCountryFromRoadtripCommandHandlerTests
{
    private readonly Mock<IRoadtripRepository> _roadtripRepository = new();
    private readonly RemoveCountryFromRoadtripCommandHandler _removeCountryHandler;

    public RemoveCountryFromRoadtripCommandHandlerTests()
    {
        _removeCountryHandler = new(_roadtripRepository.Object);
    }

    [Fact]
    public async Task GivenMissingRoadtripWhenCountryIsRemovedThenDoesNotSave()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync((Roadtrip?)null);

        Assert.False(await _removeCountryHandler.HandleAsync(new(UserId: DefaultUserId, CountryCode: FranceCountryCode), NoCancellation));
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GivenAbsentCountryWhenCountryIsRemovedThenDoesNotSave()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(CreateRoadtrip(FranceCountryCode));
        Assert.False(await _removeCountryHandler.HandleAsync(new(UserId: DefaultUserId, CountryCode: SpainCountryCode), NoCancellation));
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GivenPresentCountryWhenCountryIsRemovedThenSavesRoadtrip()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(CreateRoadtrip(FranceCountryCode, SpainCountryCode));
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Single().Value == SpainCountryCode), NoCancellation)).Returns(Task.CompletedTask);
        Assert.True(await _removeCountryHandler.HandleAsync(new(UserId: DefaultUserId, CountryCode: FranceCountryCode), NoCancellation));
        _roadtripRepository.VerifyAll();
    }
}
