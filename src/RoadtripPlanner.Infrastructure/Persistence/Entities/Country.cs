namespace RoadtripPlanner.Infrastructure.Persistence.Entities;
public sealed class Country
{
    public string CountryCode { get; set; } = null!;
    public string CommonName { get; set; } = null!;
    public string[] Capitals { get; set; } = [];
    public string Region { get; set; } = null!;
    public long Population { get; set; }
    public string FlagUrl { get; set; } = null!;
}
