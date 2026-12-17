namespace RoadtripPlanner.Infrastructure.Persistence.Entities;
public sealed class Roadtrip
{
    public string UserId { get; set; } = null!;
    public long Version { get; set; }
    public List<RoadtripCountry> Countries { get; set; } = [];
}
