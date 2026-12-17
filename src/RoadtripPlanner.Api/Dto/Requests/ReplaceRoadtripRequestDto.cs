namespace RoadtripPlanner.Api.Dto.Requests;

public sealed class ReplaceRoadtripRequestDto
{
    [Required]
    [JsonPropertyName("countries")]
    public string[] CountryCodes { get; init; } = null!;
}
