namespace RoadtripPlanner.Api.Contracts.Requests;

public sealed class AddCountryToRoadtripRequest
{
    [Required]
    [JsonPropertyName("cca3")]
    public string CountryCode { get; init; } = null!;
}
