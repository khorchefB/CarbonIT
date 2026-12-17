namespace RoadtripPlanner.Infrastructure.Dto;

internal sealed record CountryImportDto(
    CountryNameImportDto Name,
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("capital")] string[] Capitals,
    string Region,
    long Population,
    CountryFlagImportDto Flag);
