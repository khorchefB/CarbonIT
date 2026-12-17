namespace RoadtripPlanner.Domain.Roadtrips;

public sealed class Roadtrip
{
    private readonly List<CountryCode> _countries = [];
    public string UserId { get; }
    public IReadOnlyList<CountryCode> Countries => _countries.AsReadOnly();

    public Roadtrip(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        UserId = userId;
    }

    public void AddCountry(CountryCode country)
    {
        ArgumentNullException.ThrowIfNull(country);
        if (_countries.Contains(country)) throw new DuplicateCountryException(country.Value);
        _countries.Add(country);
    }

    public bool RemoveCountry(CountryCode country)
    {
        ArgumentNullException.ThrowIfNull(country);
        return _countries.Remove(country);
    }

    public void ReplaceCountries(IEnumerable<CountryCode> countries)
    {
        ArgumentNullException.ThrowIfNull(countries);
        var replacementCountries = countries.ToArray();
        var uniqueCountries = new HashSet<CountryCode>();
        foreach (var country in replacementCountries)
        {
            ArgumentNullException.ThrowIfNull(country);
            if (!uniqueCountries.Add(country)) throw new DuplicateCountryException(country.Value);
        }
        _countries.Clear();
        _countries.AddRange(replacementCountries);
    }
}
