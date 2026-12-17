namespace RoadtripPlanner.Infrastructure.Persistence.Entities;
public sealed class RoadtripCountry
{
    public string UserId { get; set; } = null!;
    public string CountryCode { get; set; } = null!;
    public int Position { get; set; }
}
