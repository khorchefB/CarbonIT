namespace RoadtripPlanner.Application.Abstractions.Interfaces;

public interface IRoadtripRepository
{
    Task<Roadtrip?> GetAsync(string userId, CancellationToken cancellationToken);
    Task SaveAsync(Roadtrip roadtrip, CancellationToken cancellationToken);
}
