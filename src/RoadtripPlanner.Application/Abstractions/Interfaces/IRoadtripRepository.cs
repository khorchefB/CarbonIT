namespace RoadtripPlanner.Application.Abstractions.Interfaces;

public interface IRoadtripRepository
{
    Task<RoadtripSnapshot?> GetAsync(string userId, CancellationToken cancellationToken);
    Task<RoadtripDto> GetRoadtripDtoAsync(string userId, CancellationToken cancellationToken);
    Task SaveAsync(Roadtrip roadtrip, CancellationToken cancellationToken);
}
