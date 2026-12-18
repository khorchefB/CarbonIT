using Microsoft.EntityFrameworkCore;
using Npgsql;
using RoadtripPlanner.Infrastructure.Persistence;
using RoadtripPlanner.Infrastructure.Persistence.Entities;
using RoadtripPlanner.IntegrationTests.Support;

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
    public async Task GivenDatabaseConstraintsWhenInvalidRoadtripDataWrittenThenRejectsItAsync(string scenario, string expectedSqlState)
    {
        // Given
        await using var dbContext = _fixture.CreateDbContext();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await CreateExistingRoadtripAsync(dbContext, _userId);

        // When
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => CreateInvalidDatabaseOperationAsync(dbContext, scenario, _userId, TestContext.Current.CancellationToken));

        // Then
        var postgresException = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(expectedSqlState, postgresException.SqlState);
        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
    }
     
    private static async Task CreateExistingRoadtripAsync(
        RoadtripDbContext dbContext,
        string user)
     {
        dbContext.Roadtrips.Add(new Roadtrip
        {
            UserId = user,
            Countries =
            [
                new RoadtripCountry
                {
                    UserId = user,
                    CountryCode = FranceCountryCode,
                    Position = 1
                }
            ]
        });

        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task CreateInvalidDatabaseOperationAsync(RoadtripDbContext dbContext, string scenario, string user, CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();

        switch (scenario)
        {
            case "duplicate-user":
                dbContext.Roadtrips.Add(new() { UserId = user });
                break;
            case "duplicate-country":
                dbContext.RoadtripCountries.Add(new() { UserId = user, CountryCode = FranceCountryCode, Position = 2 });
                break;
            case "duplicate-position":
                dbContext.RoadtripCountries.Add(new() { UserId = user, CountryCode = SpainCountryCode, Position = 1 });
                break;
            case "unknown-country":
                dbContext.RoadtripCountries.Add(new() { UserId = user, CountryCode = UnknownCountryCode, Position = 2 });
                break;
            case "missing-user":
                dbContext.RoadtripCountries.Add(new() { UserId = user + "-missing", CountryCode = FranceCountryCode, Position = 1 });
                break;
            case "zero-position":
                dbContext.RoadtripCountries.Add(new() { UserId = user, CountryCode = SpainCountryCode, Position = 0 });
                break;
            case "negative-position":
                dbContext.RoadtripCountries.Add(new() { UserId = user, CountryCode = SpainCountryCode, Position = -1 });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
