namespace RoadtripPlanner.Application.Abstractions.Interfaces;

public interface ICountryRepository
{
    Task<PaginatedResultDto<CountryDto>> GetCountriesPageAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<CountryCode>> FindExistingCountryCodesAsync(IReadOnlyCollection<CountryCode> countryCodes, CancellationToken cancellationToken);
}
