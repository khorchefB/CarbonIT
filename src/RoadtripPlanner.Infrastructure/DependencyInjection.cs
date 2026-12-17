using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoadtripPlanner.Infrastructure.Persistence.Repositories;
using RoadtripPlanner.Infrastructure.Seeding;

namespace RoadtripPlanner.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Resolve the connection string when creating the options, allowing test configuration overrides.
        services.AddDbContext<RoadtripDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Roadtrip")
                ?? throw new InvalidOperationException("ConnectionStrings:Roadtrip is required.")));

        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IRoadtripRepository, RoadtripRepository>();
        services.AddScoped<CountriesSeeder>();
        services.AddScoped<DatabaseInitializer>();

        return services;
    }
}
