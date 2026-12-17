namespace RoadtripPlanner.Infrastructure.Persistence.Repositories;
public sealed class CountryRepository(RoadtripDbContext dbContext) : ICountryRepository
{
    public async Task<PaginatedResultDto<CountryDto>> GetCountriesPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Countries.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= totalCount) return new([], page, pageSize, totalCount);
        var countries = await query.OrderBy(country => country.CommonName).ThenBy(country => country.CountryCode)
            .Skip((int)offset).Take(pageSize)
            .Select(country => new CountryDto(country.CommonName, country.CountryCode, country.Capitals, country.Region, country.Population, country.FlagUrl))
            .ToListAsync(cancellationToken);
        return new(countries, page, pageSize, totalCount);
    }

    public async Task<IReadOnlyCollection<CountryCode>> FindExistingCountryCodesAsync(IReadOnlyCollection<CountryCode> countryCodes, CancellationToken cancellationToken)
    {
        var countryCodeValues = countryCodes.Select(countryCode => countryCode.Value).Distinct().ToArray();
        var existingCountryCodes = await dbContext.Countries.AsNoTracking().Where(country => countryCodeValues.Contains(country.CountryCode))
            .Select(country => country.CountryCode).ToArrayAsync(cancellationToken);
        return existingCountryCodes.Select(countryCode => new CountryCode(countryCode)).ToArray();
    }
}
