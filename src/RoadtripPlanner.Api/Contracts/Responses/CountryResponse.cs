namespace RoadtripPlanner.Api.Contracts.Responses;

public sealed record CountryResponse(
    CountryNameResponse Name,
    [property: JsonPropertyName("cca3")] string CountryCode,
    [property: JsonPropertyName("capital")] string[] Capitals,
    string Region,
    long Population,
    [property: JsonPropertyName("flag")] string FlagUrl);
