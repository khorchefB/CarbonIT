namespace RoadtripPlanner.Api.Dto.Responses;

public sealed record CountryNameResponseDto(
    [property: JsonPropertyName("common")] string CommonName);
