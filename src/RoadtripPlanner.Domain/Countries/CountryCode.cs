namespace RoadtripPlanner.Domain.Countries;

public sealed record CountryCode
{
    public string Value { get; }
    public CountryCode(string? value)
    {
        if (value is null || value.Length != 3 || !value.All(char.IsAsciiLetter))
            throw new InvalidCountryCodeException(value);
        Value = value.ToUpperInvariant();
    }
    public override string ToString() => Value;
}
