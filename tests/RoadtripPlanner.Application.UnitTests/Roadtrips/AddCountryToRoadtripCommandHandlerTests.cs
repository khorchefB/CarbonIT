using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Abstractions;
using RoadtripPlanner.Application.Exception;
using RoadtripPlanner.Application.Roadtrips.Commands;
using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;
using RoadtripPlanner.Domain.Exception;
using static RoadtripPlanner.Application.UnitTests.Roadtrips.RoadtripTestData;

namespace RoadtripPlanner.Application.UnitTests.Roadtrips;

public sealed class AddCountryToRoadtripCommandHandlerTests
{
    private readonly Mock<IRoadtripRepository> _roadtripRepository = new();
    private readonly Mock<ICountryRepository> _countryRepository = new();
    private readonly AddCountryToRoadtripCommandHandler _addCountryHandler;

    public AddCountryToRoadtripCommandHandlerTests()
    {
        _addCountryHandler = new(_roadtripRepository.Object, _countryRepository.Object);
    }

    [Fact]
    public async Task GivenNewUserWhenCountryIsAddedThenSavesNewAggregateAndReturnsOrderedResult()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, cancellationToken)).ReturnsAsync((RoadtripSnapshot?)null);
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.Is<IReadOnlyCollection<CountryCode>>(c => c.Single().Value == FranceCountryCode), cancellationToken))
            .ReturnsAsync(new[] { new CountryCode(FranceCountryCode) });
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.UserId == DefaultUserId && t.Countries.Single().Value == FranceCountryCode), null, cancellationToken)).Returns(Task.CompletedTask);
        var result = await _addCountryHandler.HandleAsync(new(DefaultUserId, LowercaseFranceCountryCode), cancellationToken);
        Assert.Equal(FranceCountryCode, Assert.Single(result.Countries).CountryCode);
        Assert.Equal(1, result.Countries[0].Position);
        _roadtripRepository.VerifyAll(); _countryRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenUnknownCountryWhenCountryIsAddedThenNeverPersists()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(new RoadtripSnapshot(CreateRoadtrip(FranceCountryCode), 4));
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation))
            .ReturnsAsync(Array.Empty<CountryCode>());
        await Assert.ThrowsAsync<UnknownCountriesException>(() => _addCountryHandler.HandleAsync(new(DefaultUserId, UnknownCountryCode), NoCancellation));
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GivenDuplicateCountryWhenCountryIsAddedThenNeverPersistsOrQueriesCatalogue()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(new RoadtripSnapshot(CreateRoadtrip(FranceCountryCode), 4));
        await Assert.ThrowsAsync<DuplicateCountryException>(() => _addCountryHandler.HandleAsync(new(DefaultUserId, LowercaseFranceCountryCode), NoCancellation));
        _countryRepository.VerifyNoOtherCalls();
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
