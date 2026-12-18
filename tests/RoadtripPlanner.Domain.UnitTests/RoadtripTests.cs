using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;
using RoadtripPlanner.Domain.Exception;

namespace RoadtripPlanner.Domain.UnitTests;
public sealed class RoadtripTests
{
    private const string UserId = "user-1";

    private static string[] GetRoadTripValues(Roadtrip roadtrip) => roadtrip.Countries.Select(c => c.Value).ToArray();

    private static void PrepareRoadtrip(Roadtrip roadtrip, params string[] countryCodes)
        => roadtrip.ReplaceCountries(countryCodes.Select(countryCode => new CountryCode(countryCode)));

    [Fact]
    public void GivenValidUserIdWhenRoadtripIsCreatedThenCountriesAreEmpty()
    {
        var roadtrip = new Roadtrip(UserId);

        Assert.Equal(UserId, roadtrip.UserId);
        Assert.Empty(roadtrip.Countries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void GivenMissingUserIdWhenRoadtripIsCreatedThenThrows(string? userId)
         =>  Assert.ThrowsAny<ArgumentException>(() => new Roadtrip(userId!));

    [Fact]
    public void GivenRoadtripWhenCountryIsAddedThenItIsAppendedInOrder()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode, SpainCountryCode);

        roadtrip.AddCountry(new(ItalyCountryCode));

        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode, ItalyCountryCode }, GetRoadTripValues(roadtrip));
    }

    [Fact]
    public void GivenRoadtripWhenDuplicateCountryIsAddedThenThrowsWithoutChangingState()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode, SpainCountryCode);

        Assert.Throws<DuplicateCountryException>(() => roadtrip.AddCountry(new(LowercaseFranceCountryCode)));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetRoadTripValues(roadtrip));
    }

    [Fact]
    public void GivenRoadtripWhenCountriesAreRemovedThenOrderAndMembershipAreUpdated()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        Assert.True(roadtrip.RemoveCountry(new(SpainCountryCode)));
        Assert.Equal(new[] { FranceCountryCode, ItalyCountryCode }, GetRoadTripValues(roadtrip));

        Assert.True(roadtrip.RemoveCountry(new(FranceCountryCode)));
        Assert.Equal(new[] { ItalyCountryCode }, GetRoadTripValues(roadtrip));

        Assert.True(roadtrip.RemoveCountry(new(ItalyCountryCode)));
        Assert.Empty(roadtrip.Countries);

        Assert.False(roadtrip.RemoveCountry(new(SpainCountryCode)));
        Assert.Empty(roadtrip.Countries);
    }

    [Fact]
    public void GivenRoadtripWhenCountriesAreReplacedThenNewOrderIsUsedOrCleared()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode, SpainCountryCode, ItalyCountryCode);

        roadtrip.ReplaceCountries([new(ItalyCountryCode), new(FranceCountryCode), new(PortugalCountryCode)]);
        Assert.Equal(new[] { ItalyCountryCode, FranceCountryCode, PortugalCountryCode }, GetRoadTripValues(roadtrip));

        roadtrip.ReplaceCountries([]);
        Assert.Empty(roadtrip.Countries);
    }

    [Fact]
    public void GivenRoadtripWhenReplacementIsInvalidThenPreviousCountriesArePreserved()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode, SpainCountryCode);

        Assert.Throws<DuplicateCountryException>(() => roadtrip.ReplaceCountries([new(ItalyCountryCode), new(LowercaseItalyCountryCode)]));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetRoadTripValues(roadtrip));

        Assert.Throws<ArgumentNullException>(() => roadtrip.ReplaceCountries([new(ItalyCountryCode), null!]));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetRoadTripValues(roadtrip));

        // lol
        static IEnumerable<CountryCode> Broken()
        {
            yield return new(SpainCountryCode);
            throw new InvalidOperationException();
        }

        Assert.Throws<InvalidOperationException>(() => roadtrip.ReplaceCountries(Broken()));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, GetRoadTripValues(roadtrip));
    }

    [Fact]
    public void GivenRoadtripWhenNullArgumentsArePassedThenThrowsWithoutChangingState()
    {
        var roadtrip = new Roadtrip(UserId);
        PrepareRoadtrip(roadtrip, FranceCountryCode);

        Assert.Throws<ArgumentNullException>(() => roadtrip.AddCountry(null!));
        Assert.Throws<ArgumentNullException>(() => roadtrip.RemoveCountry(null!));
        Assert.Throws<ArgumentNullException>(() => roadtrip.ReplaceCountries(null!));
        Assert.Equal(new[] { FranceCountryCode }, GetRoadTripValues(roadtrip));
    }

    [Fact]
    public void GivenRoadtripWhenCountriesAreExposedOrInputIsChangedThenStateRemainsProtected()
    {
        var roadtrip = new Roadtrip(UserId);
        var countriesCodes = new List<CountryCode> { new(FranceCountryCode) };

        roadtrip.ReplaceCountries(countriesCodes);
        countriesCodes.Clear();

        Assert.Single(roadtrip.Countries);
        var countries = Assert.IsAssignableFrom<IList<CountryCode>>(roadtrip.Countries);
        Assert.Throws<NotSupportedException>(() => countries.Add(new(SpainCountryCode)));
        Assert.Equal(new[] { FranceCountryCode }, GetRoadTripValues(roadtrip));
    }
}
