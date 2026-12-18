using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Exception;

namespace RoadtripPlanner.Domain.UnitTests;
public sealed class CountryCodeTests
{
    [Theory]
    [InlineData(LowercaseFranceCountryCode, FranceCountryCode)]
    [InlineData(LowercaseSpainCountryCode, SpainCountryCode)]
    [InlineData(ItalyCountryCode, ItalyCountryCode)]
    public void GivenValidCountryCodeWhenConstructedThenNormalizesValue(string input, string expected)
    {
        var countryCode = new CountryCode(input);
        var value = countryCode.Value;

        Assert.Equal(expected, value);
        Assert.Equal(expected, countryCode.ToString());
    }

    [Theory]
    [InlineData(null)] 
    [InlineData("")] 
    [InlineData(" ")] 
    [InlineData("FR")] 
    [InlineData("FRAN")]
    [InlineData("123")] 
    [InlineData(InvalidCountryCode)] 
    [InlineData("F A")] 
    [InlineData("ÉSP")] 
    [InlineData(" FRA")]
    public void GivenInvalidCountryCodeWhenConstructedThenThrows(string? value)
    {
        Assert.Throws<InvalidCountryCodeException>(() => new CountryCode(value));
    }

    [Fact]
    public void GivenEquivalentNormalizedCountryCodesWhenComparedThenAreEqual()
    {
        var lowercaseFrance = new CountryCode(LowercaseFranceCountryCode);
        var france = new CountryCode(FranceCountryCode);
        var spain = new CountryCode(SpainCountryCode);

        Assert.Equal(lowercaseFrance, france);
        Assert.Equal(lowercaseFrance.GetHashCode(), france.GetHashCode());
        Assert.NotEqual(france, spain);
    }
}
