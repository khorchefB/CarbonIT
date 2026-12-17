namespace RoadtripPlanner.Infrastructure.Seeding.Dto;

internal sealed record CountryFlagImport(
    [property: JsonPropertyName("png")] string ImageUrl);
