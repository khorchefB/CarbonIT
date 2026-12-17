using Microsoft.EntityFrameworkCore;
using RoadtripPlanner.Infrastructure.Persistence;
using RoadtripPlanner.Infrastructure.Seeding;
using Testcontainers.PostgreSql;

namespace RoadtripPlanner.IntegrationTests.Support;

[CollectionDefinition("PostgreSQL")]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    public string ConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await ConfigureDatabaseAsync();
        await InitializeDatabaseSchemaAsync();
    }

    private async Task ConfigureDatabaseAsync()
    {
        var configured = Environment.GetEnvironmentVariable("ROADTRIP_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(configured))
        {
            _container = new PostgreSqlBuilder()
                .WithDatabase("roadtrip_tests").WithUsername("roadtrip").WithPassword("roadtrip_test").Build();
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }
        else ConnectionString = configured;
    }

    private async Task InitializeDatabaseSchemaAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
        await new CountriesSeeder(dbContext).SeedAsync();
    }

    public RoadtripDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<RoadtripDbContext>().UseNpgsql(ConnectionString).Options;
        return new RoadtripDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
    }
    public static string NewUser() => $"test-{Guid.NewGuid():N}";
}
