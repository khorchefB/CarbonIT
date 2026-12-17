using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;
using RoadtripPlanner.Domain.Exception;

namespace RoadtripPlanner.Domain.UnitTests;
public sealed class RoadtripTests
{
    private const string UserId = "user-1";
    private readonly Roadtrip _roadtrip = new(UserId);

    private void PrepareRoadtrip(params string[] countryCodes)
        => _roadtrip.ReplaceCountries(countryCodes.Select(countryCode => new CountryCode(countryCode)));
    private static string[] Values(Roadtrip roadtrip) => roadtrip.Countries.Select(c => c.Value).ToArray();

    [Fact] public void NewRoadtrip_IsEmpty() => Assert.Empty(_roadtrip.Countries);

    [Theory] [InlineData(null)] [InlineData("")] [InlineData(" ")]
    public void Constructor_RejectsMissingUserId(string? userId) => Assert.ThrowsAny<ArgumentException>(() => new Roadtrip(userId!));

    [Fact]
    public void AddCountry_AppendsInOrder()
    {
        PrepareRoadtrip(FranceCountryCode, SpainCountryCode);
        _roadtrip.AddCountry(new(ItalyCountryCode));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode, ItalyCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void AddCountry_DuplicateDoesNotMutateState()
    {
        PrepareRoadtrip(FranceCountryCode, SpainCountryCode);
        Assert.Throws<DuplicateCountryException>(() => _roadtrip.AddCountry(new(LowercaseFranceCountryCode)));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, Values(_roadtrip));
    }

    [Theory] [InlineData(FranceCountryCode, SpainCountryCode, ItalyCountryCode)]
    [InlineData(SpainCountryCode, FranceCountryCode, ItalyCountryCode)]
    [InlineData(ItalyCountryCode, FranceCountryCode, SpainCountryCode)]
    public void RemoveCountry_PreservesRelativeOrder(string countryCode, string firstExpectedCountryCode, string secondExpectedCountryCode)
    {
        PrepareRoadtrip(FranceCountryCode, SpainCountryCode, ItalyCountryCode);
        Assert.True(_roadtrip.RemoveCountry(new(countryCode)));
        Assert.Equal(new[] { firstExpectedCountryCode, secondExpectedCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void RemoveCountry_AbsentIsNoOp()
    {
        PrepareRoadtrip(FranceCountryCode);
        Assert.False(_roadtrip.RemoveCountry(new(SpainCountryCode)));
        Assert.Equal(new[] { FranceCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void RemoveCountry_LastCountryLeavesEmptyTrip()
    {
        PrepareRoadtrip(FranceCountryCode);
        Assert.True(_roadtrip.RemoveCountry(new(FranceCountryCode)));
        Assert.Empty(_roadtrip.Countries);
    }

    [Fact]
    public void ReplaceCountries_UsesNewOrder()
    {
        PrepareRoadtrip(FranceCountryCode, SpainCountryCode, ItalyCountryCode);
        _roadtrip.ReplaceCountries([new(ItalyCountryCode), new(FranceCountryCode), new(PortugalCountryCode)]);
        Assert.Equal(new[] { ItalyCountryCode, FranceCountryCode, PortugalCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void ReplaceCountries_EmptyClearsTrip()
    {
        PrepareRoadtrip(FranceCountryCode);
        _roadtrip.ReplaceCountries([]);
        Assert.Empty(_roadtrip.Countries);
    }

    [Fact]
    public void ReplaceCountries_DuplicatePreservesPreviousState()
    {
        PrepareRoadtrip(FranceCountryCode, SpainCountryCode);
        Assert.Throws<DuplicateCountryException>(() => _roadtrip.ReplaceCountries([new(ItalyCountryCode), new(LowercaseItalyCountryCode)]));
        Assert.Equal(new[] { FranceCountryCode, SpainCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void ReplaceCountries_NullCountryPreservesPreviousState()
    {
        PrepareRoadtrip(FranceCountryCode);
        Assert.Throws<ArgumentNullException>(() => _roadtrip.ReplaceCountries([new(SpainCountryCode), null!]));
        Assert.Equal(new[] { FranceCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void ReplaceCountries_EnumerationFailurePreservesPreviousState()
    {
        PrepareRoadtrip(FranceCountryCode);
        static IEnumerable<CountryCode> Broken()
        {
            yield return new(SpainCountryCode);
            throw new InvalidOperationException();
        }
        Assert.Throws<InvalidOperationException>(() => _roadtrip.ReplaceCountries(Broken()));
        Assert.Equal(new[] { FranceCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void Countries_CannotBeMutatedFromOutside()
    {
        PrepareRoadtrip(FranceCountryCode);
        var list = Assert.IsAssignableFrom<IList<CountryCode>>(_roadtrip.Countries);
        Assert.Throws<NotSupportedException>(() => list.Add(new(SpainCountryCode)));
        Assert.Equal(new[] { FranceCountryCode }, Values(_roadtrip));
    }

    [Fact]
    public void ReplaceCountries_CopiesInputCollection()
    {
        var input = new List<CountryCode> { new(FranceCountryCode) };
        _roadtrip.ReplaceCountries(input);
        input.Clear();
        Assert.Single(_roadtrip.Countries);
    }
}
