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

    public async Task SaveAsync(Roadtrip roadtrip, long? expectedVersion, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        // Claim the aggregate before touching children. The parent row lock lasts until commit.
        var affectedRows = expectedVersion is null
            ? await dbContext.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO roadtrips (user_id, version) VALUES ({roadtrip.UserId}, 1) ON CONFLICT (user_id) DO NOTHING", cancellationToken)
            : await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE roadtrips SET version = version + 1 WHERE user_id = {roadtrip.UserId} AND version = {expectedVersion.Value}", cancellationToken);
        if (affectedRows != 1) throw new RoadtripConcurrencyException();

        // Delete first to avoid transient unique-position collisions on reorder.
        await dbContext.RoadtripCountries.Where(x => x.UserId == roadtrip.UserId).ExecuteDeleteAsync(cancellationToken);
        var roadtripCountries = roadtrip.Countries.Select((country, index) => new RoadtripCountry
        {
            UserId = roadtrip.UserId, CountryCode = country.Value, Position = index + 1
        }).ToArray();
        dbContext.RoadtripCountries.AddRange(roadtripCountries);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            // ExecuteDelete bypasses tracking; detach only the roadtrip countries owned by this operation.
            // This also permits repeated saves in the same scoped context.
            foreach (var roadtripCountry in roadtripCountries) dbContext.Entry(roadtripCountry).State = EntityState.Detached;
        }
    }
}
