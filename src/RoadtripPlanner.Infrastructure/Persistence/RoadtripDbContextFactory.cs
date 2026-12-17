using Microsoft.EntityFrameworkCore.Design;

namespace RoadtripPlanner.Infrastructure.Persistence;

public sealed class RoadtripDbContextFactory : IDesignTimeDbContextFactory<RoadtripDbContext>
{
    public RoadtripDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Roadtrip")
            ?? "Host=localhost;Port=5432;Database=roadtrip_planner;Username=roadtrip;Password=roadtrip_dev";
        var options = new DbContextOptionsBuilder<RoadtripDbContext>().UseNpgsql(connectionString).Options;
        return new RoadtripDbContext(options);
    }
}
