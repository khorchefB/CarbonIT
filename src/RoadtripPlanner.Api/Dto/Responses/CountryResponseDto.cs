namespace RoadtripPlanner.Api.Dto.Responses;

public sealed record CountryResponseDto(
    CountryNameResponseDto Name,
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("capital")] string[] Capitals,
    string Region,
    long Population,
    [property: JsonPropertyName("flag")] string FlagUrl);
