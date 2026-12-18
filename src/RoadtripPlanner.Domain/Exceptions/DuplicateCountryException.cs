namespace RoadtripPlanner.Domain.Exception;
public sealed class DuplicateCountryException(string countryCode)
    : global::System.Exception($"Country '{countryCode}' already exists in the roadtrip.") { }
