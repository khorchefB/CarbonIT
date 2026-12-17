namespace RoadtripPlanner.Api.Dto.Responses;

public sealed record RoadtripResponseDto(IReadOnlyList<RoadtripCountryResponseDto> Countries);
