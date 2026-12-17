namespace RoadtripPlanner.Application.Countries.Queries;
public sealed record GetCountriesQuery(int Page = 1, int PageSize = 10) : IQuery<PaginatedResultDto<CountryDto>>;
