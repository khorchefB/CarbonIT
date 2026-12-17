namespace RoadtripPlanner.Api.Contracts.Requests;

public sealed class ReplaceRoadtripRequest
{
    [Required]
    [JsonPropertyName("countries")]
    public string[] CountryCodes { get; init; } = null!;
}
