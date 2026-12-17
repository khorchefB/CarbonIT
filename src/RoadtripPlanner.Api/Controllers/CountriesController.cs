using RoadtripPlanner.Application.Countries.Queries;

namespace RoadtripPlanner.Api.Controllers;
[ApiController]
[Route("api/countries")]
public sealed class CountriesController(
    IQueryHandler<GetCountriesQuery, PaginatedResultDto<CountryDto>> handler)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<CountryResponseDto>>> GetCountriesAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => Ok(ResponseMapper.ToResponse(await handler.HandleAsync(new(page, pageSize), cancellationToken)));
}
