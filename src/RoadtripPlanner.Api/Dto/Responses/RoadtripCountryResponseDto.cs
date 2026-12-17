namespace RoadtripPlanner.Api.Dto.Responses;

public sealed record RoadtripCountryResponseDto(
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("order")] int Position);
