namespace RoadtripPlanner.Infrastructure.Dto;

internal sealed record CountryFlagImportDto(
    [property: JsonPropertyName("png")] string ImageUrl);
