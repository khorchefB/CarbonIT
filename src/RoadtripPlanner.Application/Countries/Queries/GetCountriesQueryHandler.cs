namespace RoadtripPlanner.Application.Countries.Queries;
public sealed class GetCountriesQueryHandler(ICountryRepository countryRepository)
    : IQueryHandler<GetCountriesQuery, PaginatedResultDto<CountryDto>>
{
    public Task<PaginatedResultDto<CountryDto>> HandleAsync(GetCountriesQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100) throw new InvalidPaginationException();
        return countryRepository.GetCountriesPageAsync(query.Page, query.PageSize, cancellationToken);
    }
}
