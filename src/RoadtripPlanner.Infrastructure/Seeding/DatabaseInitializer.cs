using Microsoft.EntityFrameworkCore;
using RoadtripPlanner.Infrastructure.Seeding;

namespace RoadtripPlanner.Infrastructure.Persistence;

public sealed class DatabaseInitializer(
    RoadtripDbContext dbContext,
    CountriesSeeder countriesSeeder)
{
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        await countriesSeeder.SeedAsync(cancellationToken);
    }
}
