using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Exception;
using RoadtripPlanner.Application.Roadtrips.Commands;
using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;
using static RoadtripPlanner.Application.UnitTests.Roadtrips.RoadtripTestData;

namespace RoadtripPlanner.Application.UnitTests.Roadtrips;

public sealed class ReplaceRoadtripCommandHandlerTests
{
    private readonly Mock<IRoadtripRepository> _roadtripRepository = new();
    private readonly Mock<ICountryRepository> _countryRepository = new();
    private readonly ReplaceRoadtripCommandHandler _replaceRoadtripHandler;

    public ReplaceRoadtripCommandHandlerTests()
    {
        _replaceRoadtripHandler = new(_roadtripRepository.Object, _countryRepository.Object);
    }

    [Fact]
    public async Task GivenMissingRoadtripWhenCountriesAreReplacedThenSavesRoadtrip()
    {
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation))
            .ReturnsAsync(new[] { new CountryCode(FranceCountryCode) });
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Single().Value == FranceCountryCode), NoCancellation)).Returns(Task.CompletedTask);

        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [FranceCountryCode]), NoCancellation);

        Assert.Equal(FranceCountryCode, Assert.Single(result.Countries).CountryCode);
        _roadtripRepository.VerifyAll();
        _countryRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenCountriesWhenRoadtripIsReplacedThenSavesNewOrder()
    {
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation))
            .ReturnsAsync(new[] { new CountryCode(FranceCountryCode), new CountryCode(ItalyCountryCode) });
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Select(c => c.Value).SequenceEqual(new[] { ItalyCountryCode, FranceCountryCode })), NoCancellation)).Returns(Task.CompletedTask);
        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [ItalyCountryCode, FranceCountryCode]), NoCancellation);
        Assert.Equal(new[] { ItalyCountryCode, FranceCountryCode }, result.Countries.Select(c => c.CountryCode));
        _roadtripRepository.VerifyAll(); _countryRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenUnknownCountryWhenCountriesAreReplacedThenRejectsWholeCommand()
    {
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation)).ReturnsAsync(new[] { new CountryCode(ItalyCountryCode) });
        await Assert.ThrowsAsync<UnknownCountriesException>(() => _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [ItalyCountryCode, UnknownCountryCode]), NoCancellation));
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GivenEmptyCountryListWhenRoadtripIsReplacedThenSavesWithoutCatalogueLookup()
    {
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Count == 0), NoCancellation)).Returns(Task.CompletedTask);
        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, []), NoCancellation);
        Assert.Empty(result.Countries);
        _roadtripRepository.VerifyAll(); _countryRepository.VerifyNoOtherCalls();
    }
}
