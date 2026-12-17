using Roadtrip = RoadtripPlanner.Domain.Roadtrips.Roadtrip;

namespace RoadtripPlanner.Infrastructure.Persistence.Repositories;
public sealed class RoadtripRepository(RoadtripDbContext dbContext) : IRoadtripRepository
{
    public async Task<RoadtripSnapshot?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        // One statement: the version and ordered children share the same database snapshot.
        var persistedRoadtrip = await dbContext.Roadtrips.AsNoTracking().AsSingleQuery().Include(x => x.Countries)
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (persistedRoadtrip is null) return null;
        var aggregate = new Roadtrip(userId);
        aggregate.ReplaceCountries(persistedRoadtrip.Countries.OrderBy(x => x.Position).Select(x => new CountryCode(x.CountryCode)));
        return new(aggregate, persistedRoadtrip.Version);
    }

    public async Task<RoadtripDto> GetRoadtripDtoAsync(string userId, CancellationToken cancellationToken)
    {
        var countries = await dbContext.RoadtripCountries.AsNoTracking().Where(country => country.UserId == userId)
            .OrderBy(country => country.Position).Select(country => new RoadtripCountryDto(country.CountryCode, country.Position))
            .ToListAsync(cancellationToken);
        return new(countries);
    }

    public async Task SaveAsync(
    Roadtrip roadtrip,
    long? expectedVersion,
    CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var affectedRows = await ClaimRoadtripAsync(
            roadtrip,
            expectedVersion,
            cancellationToken);

        if (affectedRows != 1)
            throw new RoadtripConcurrencyException();

        await dbContext.RoadtripCountries
            .Where(x => x.UserId == roadtrip.UserId)
            .ExecuteDeleteAsync(cancellationToken);

        var countries = roadtrip.Countries
            .Select((country, index) => new RoadtripCountry
            {
                UserId = roadtrip.UserId,
                CountryCode = country.Value,
                Position = index + 1
            })
            .ToArray();

        dbContext.RoadtripCountries.AddRange(countries);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            foreach (var country in countries)
            {
                dbContext.Entry(country).State =
                    EntityState.Detached;
            }
        }
    }

    private async Task<int> ClaimRoadtripAsync(
    Roadtrip roadtrip,
    long? expectedVersion,
    CancellationToken cancellationToken)
    {
        if (expectedVersion is null)
        {
            return await dbContext.Database
                .ExecuteSqlInterpolatedAsync(
                    $"""
                INSERT INTO roadtrips (user_id, version)
                VALUES ({roadtrip.UserId}, 1)
                ON CONFLICT (user_id) DO NOTHING
                """,
                    cancellationToken);
        }

        return await dbContext.Roadtrips
            .Where(x => x.UserId == roadtrip.UserId
                     && x.Version == expectedVersion.Value)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.Version,
                    x => x.Version + 1),
                cancellationToken);
    }
}
