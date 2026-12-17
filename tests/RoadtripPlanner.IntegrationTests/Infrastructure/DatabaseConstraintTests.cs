using Microsoft.EntityFrameworkCore;
using Npgsql;
using RoadtripPlanner.IntegrationTests.Support;
using RoadtripPlanner.Infrastructure.Persistence;

namespace RoadtripPlanner.IntegrationTests.Infrastructure;
[Collection(PostgreSqlCollection.Name)]
public sealed class DatabaseConstraintTests(PostgresFixture fixture)
{
    private readonly PostgresFixture _fixture = fixture;
    private readonly string _userId = PostgresFixture.NewUser();

    [Theory]
    [InlineData("duplicate-user", PostgresErrorCodes.UniqueViolation)]
    [InlineData("duplicate-country", PostgresErrorCodes.UniqueViolation)]
    [InlineData("duplicate-position", PostgresErrorCodes.UniqueViolation)]
    [InlineData("unknown-country", PostgresErrorCodes.ForeignKeyViolation)]
    [InlineData("missing-user", PostgresErrorCodes.ForeignKeyViolation)]
    [InlineData("zero-position", PostgresErrorCodes.CheckViolation)]
    [InlineData("negative-position", PostgresErrorCodes.CheckViolation)]
    [InlineData("zero-version", PostgresErrorCodes.CheckViolation)]
    public async Task GivenDatabaseConstraintsWhenInvalidRoadtripDataWrittenThenRejectsItAsync(string scenario, string expectedSqlState)
    {
        // Given
        await using var dbContext = _fixture.CreateDbContext();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await CreateExistingRoadtripAsync(dbContext, _userId);

        var invalidOperation = CreateInvalidDatabaseOperation(scenario, _userId);

        // When
        var exception = await Assert.ThrowsAsync<PostgresException>(() => dbContext.Database.ExecuteSqlInterpolatedAsync(invalidOperation, TestContext.Current.CancellationToken));
        // Then
        Assert.Equal(expectedSqlState, exception.SqlState);
        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
    }
    private static async Task CreateExistingRoadtripAsync(RoadtripDbContext dbContext, string user)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO roadtrips (user_id, version) VALUES ({user}, 1)");
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {FranceCountryCode}, 1)");
    }

    private static FormattableString CreateInvalidDatabaseOperation(string scenario, string user)
    {
        return scenario switch
        {
            "duplicate-user" => $"INSERT INTO roadtrips VALUES ({user}, 1)",
            "duplicate-country" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {FranceCountryCode}, 2)",
            "duplicate-position" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {SpainCountryCode}, 1)",
            "unknown-country" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {UnknownCountryCode}, 2)",
            "missing-user" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user + "-missing"}, {FranceCountryCode}, 1)",
            "zero-position" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {SpainCountryCode}, 0)",
            "negative-position" => $"INSERT INTO roadtrip_countries (user_id, cca3, position) VALUES ({user}, {SpainCountryCode}, -1)",
            "zero-version" => $"UPDATE roadtrips SET version=0 WHERE user_id={user}",
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
    }
}
