namespace RoadtripPlanner.Infrastructure.Seeding.Dto;

internal sealed record CountryNameImport(
    [property: JsonPropertyName("common")] string CommonName);
