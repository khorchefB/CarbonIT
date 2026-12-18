using Moq;
using RoadtripPlanner.Application.Abstractions.Interfaces;
using RoadtripPlanner.Application.Abstractions;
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
    public async Task GivenMissingRoadtripWhenCountriesAreReplacedThenSavesWithoutExpectedVersion()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync((RoadtripSnapshot?)null);
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation))
            .ReturnsAsync(new[] { new CountryCode(FranceCountryCode) });
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Single().Value == FranceCountryCode), null, NoCancellation)).Returns(Task.CompletedTask);

        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [FranceCountryCode]), NoCancellation);

        Assert.Equal(FranceCountryCode, Assert.Single(result.Countries).CountryCode);
        _roadtripRepository.VerifyAll();
        _countryRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenExistingRoadtripWhenCountriesAreReplacedThenPassesExpectedVersionAndNewOrder()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(new RoadtripSnapshot(CreateRoadtrip(FranceCountryCode, SpainCountryCode), 8));
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation))
            .ReturnsAsync(new[] { new CountryCode(FranceCountryCode), new CountryCode(ItalyCountryCode) });
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Select(c => c.Value).SequenceEqual(new[] { ItalyCountryCode, FranceCountryCode })), 8, NoCancellation)).Returns(Task.CompletedTask);
        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [ItalyCountryCode, FranceCountryCode]), NoCancellation);
        Assert.Equal(new[] { ItalyCountryCode, FranceCountryCode }, result.Countries.Select(c => c.CountryCode));
        _roadtripRepository.VerifyAll(); _countryRepository.VerifyAll();
    }

    [Fact]
    public async Task GivenUnknownCountryWhenCountriesAreReplacedThenRejectsWholeCommand()
    {
        var original = CreateRoadtrip(FranceCountryCode, SpainCountryCode);
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(new RoadtripSnapshot(original, 1));
        _countryRepository.Setup(x => x.FindExistingCountryCodesAsync(It.IsAny<IReadOnlyCollection<CountryCode>>(), NoCancellation)).ReturnsAsync(new[] { new CountryCode(ItalyCountryCode) });
        await Assert.ThrowsAsync<UnknownCountriesException>(() => _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, [ItalyCountryCode, UnknownCountryCode]), NoCancellation));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, original.Countries.Select(c => c.Value));
        _roadtripRepository.Verify(x => x.SaveAsync(It.IsAny<Roadtrip>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GivenEmptyCountryListWhenRoadtripIsReplacedThenSavesWithoutCatalogueLookup()
    {
        _roadtripRepository.Setup(x => x.GetAsync(DefaultUserId, NoCancellation)).ReturnsAsync(new RoadtripSnapshot(CreateRoadtrip(FranceCountryCode), 1));
        _roadtripRepository.Setup(x => x.SaveAsync(It.Is<Roadtrip>(t => t.Countries.Count == 0), 1, NoCancellation)).Returns(Task.CompletedTask);
        var result = await _replaceRoadtripHandler.HandleAsync(new(DefaultUserId, []), NoCancellation);
        Assert.Empty(result.Countries);
        _roadtripRepository.VerifyAll(); _countryRepository.VerifyNoOtherCalls();
    }
}
