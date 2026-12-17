namespace RoadtripPlanner.Api.Dto.Requests;

public sealed class AddCountryToRoadtripRequestDto
{
    [Required]
    [JsonPropertyName("cca3")]
    public string CountryCode { get; init; } = null!;
}
