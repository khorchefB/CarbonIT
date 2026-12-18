using Roadtrip = RoadtripPlanner.Domain.Roadtrips.Roadtrip;
using PersistedRoadtrip = RoadtripPlanner.Infrastructure.Persistence.Entities.Roadtrip;

namespace RoadtripPlanner.Infrastructure.Persistence.Repositories;
public sealed class RoadtripRepository(RoadtripDbContext dbContext) : IRoadtripRepository
{
    public async Task<Roadtrip?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        var persistedRoadtrip = await dbContext.Roadtrips.AsNoTracking().AsSingleQuery().Include(x => x.Countries)
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (persistedRoadtrip is null) return null;
        var aggregate = new Roadtrip(userId);
        aggregate.ReplaceCountries(persistedRoadtrip.Countries.OrderBy(x => x.Position).Select(x => new CountryCode(x.CountryCode)));
        return aggregate;
    }

    public async Task SaveAsync(Roadtrip roadtrip, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var persistedRoadtrip = await dbContext.Roadtrips
            .Include(entity => entity.Countries)
            .SingleOrDefaultAsync(entity => entity.UserId == roadtrip.UserId, cancellationToken);

        if (persistedRoadtrip is null)
        {
            persistedRoadtrip = new PersistedRoadtrip
            {
                UserId = roadtrip.UserId
            };
            dbContext.Roadtrips.Add(persistedRoadtrip);
        }
        else if (persistedRoadtrip.Countries.Count > 0)
        {
            dbContext.RoadtripCountries.RemoveRange(persistedRoadtrip.Countries);
            persistedRoadtrip.Countries.Clear();
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        persistedRoadtrip.Countries.AddRange(roadtrip.Countries.Select((country, index) => new RoadtripCountry
        {
            UserId = roadtrip.UserId,
            CountryCode = country.Value,
            Position = index + 1
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
