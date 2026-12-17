namespace RoadtripPlanner.Api.Contracts.Responses;

public sealed record RoadtripResponse(IReadOnlyList<RoadtripCountryResponse> Countries);
