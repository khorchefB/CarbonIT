using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Exception;

namespace RoadtripPlanner.Domain.UnitTests;
public sealed class CountryCodeTests
{
    [Theory]
    [InlineData(LowercaseFranceCountryCode, FranceCountryCode)]
    [InlineData("Esp", SpainCountryCode)]
    [InlineData(ItalyCountryCode, ItalyCountryCode)]
    public void Constructor_NormalizesValidCode(string input, string expected) => Assert.Equal(expected, new CountryCode(input).Value);

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData(" ")] [InlineData("FR")] [InlineData("FRAN")]
    [InlineData("123")] [InlineData(InvalidCountryCode)] [InlineData("F A")] [InlineData("ÉSP")] [InlineData(" FRA")]
    public void Constructor_RejectsInvalidCode(string? value) => Assert.Throws<InvalidCountryCodeException>(() => new CountryCode(value));

    [Fact]
    public void Equality_IsByNormalizedValue()
    {
        Assert.Equal(new CountryCode(LowercaseFranceCountryCode), new CountryCode(FranceCountryCode));
        Assert.Equal(new CountryCode(LowercaseFranceCountryCode).GetHashCode(), new CountryCode(FranceCountryCode).GetHashCode());
        Assert.NotEqual(new CountryCode(FranceCountryCode), new CountryCode(SpainCountryCode));
    }
}
