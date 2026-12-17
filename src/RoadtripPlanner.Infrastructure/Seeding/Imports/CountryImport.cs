namespace RoadtripPlanner.Infrastructure.Seeding.Dto;

internal sealed record CountryImport(
    CountryNameImport Name,
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("capital")] string[] Capitals,
    string Region,
    long Population,
    CountryFlagImport Flag);
