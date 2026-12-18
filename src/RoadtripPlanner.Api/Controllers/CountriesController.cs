using RoadtripPlanner.Api.Contracts.Responses;
using RoadtripPlanner.Application.Countries.Queries;

namespace RoadtripPlanner.Api.Controllers;
[ApiController]
[Route(ApiRoutes.Countries)]
public sealed class CountriesController(
    IQueryHandler<GetCountriesQuery, PaginatedResultDto<CountryDto>> handler)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<CountryResponse>>> GetCountriesAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => Ok(ResponseMapper.ToResponse(await handler.HandleAsync(new(page, pageSize), cancellationToken)));
}
