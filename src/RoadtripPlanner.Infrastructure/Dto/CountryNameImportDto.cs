namespace RoadtripPlanner.Infrastructure.Dto;

internal sealed record CountryNameImportDto(
    [property: JsonPropertyName("common")] string CommonName);
