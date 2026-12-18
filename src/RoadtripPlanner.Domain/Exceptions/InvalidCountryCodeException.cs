namespace RoadtripPlanner.Domain.Exception;
public sealed class InvalidCountryCodeException(string? value)
    : global::System.Exception($"Invalid CCA3 country code: '{value}'. Expected three ASCII letters.") { }
