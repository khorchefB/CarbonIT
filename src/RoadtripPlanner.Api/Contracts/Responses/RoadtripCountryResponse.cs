namespace RoadtripPlanner.Api.Contracts.Responses;

public sealed record RoadtripCountryResponse(
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("order")] int Position);
