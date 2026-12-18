namespace RoadtripPlanner.Infrastructure.Persistence.Entities;
public sealed class Roadtrip
{
    public string UserId { get; set; } = null!;
    public List<RoadtripCountry> Countries { get; set; } = [];
}
