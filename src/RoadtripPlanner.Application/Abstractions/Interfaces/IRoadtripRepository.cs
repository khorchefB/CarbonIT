namespace RoadtripPlanner.Application.Abstractions.Interfaces;

public interface IRoadtripRepository
{
    Task<RoadtripSnapshot?> GetAsync(string userId, CancellationToken cancellationToken);
    Task<RoadtripDto> GetRoadtripDtoAsync(string userId, CancellationToken cancellationToken);
    // null means the caller expects no existing roadtrip; otherwise compare-and-swap.
    Task SaveAsync(Roadtrip roadtrip, long? expectedVersion, CancellationToken cancellationToken);
}
