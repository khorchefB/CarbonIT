namespace RoadtripPlanner.Application.Exception;

public sealed class UnknownCountriesException(IEnumerable<string> countryCodes)
    : global::System.Exception($"Unknown countries: {string.Join(", ", countryCodes)}.") { }
