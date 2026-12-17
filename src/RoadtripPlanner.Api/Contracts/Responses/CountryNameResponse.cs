namespace RoadtripPlanner.Api.Contracts.Responses;

public sealed record CountryNameResponse(
    [property: JsonPropertyName("common")] string CommonName);
