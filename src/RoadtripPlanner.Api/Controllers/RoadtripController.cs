using RoadtripPlanner.Api.Contracts.Requests;
using RoadtripPlanner.Api.Contracts.Responses;
using RoadtripPlanner.Application.Abstractions.Commands;
using RoadtripPlanner.Application.Roadtrips.Commands;
using RoadtripPlanner.Application.Roadtrips.Queries;

namespace RoadtripPlanner.Api.Controllers;
[ApiController]
[Route("api/roadtrip")]
public sealed class RoadtripController(
    ICurrentUser currentUser,
    IQueryHandler<GetRoadtripQuery, RoadtripDto> getRoadtripHandler,
    ICommandHandler<ReplaceRoadtripCommand, RoadtripDto> replaceRoadtripHandler,
    ICommandHandler<AddCountryToRoadtripCommand, RoadtripDto> addCountryHandler,
    ICommandHandler<RemoveCountryFromRoadtripCommand, bool> removeCountryHandler)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<RoadtripResponse>> GetRoadtripAsync(
        CancellationToken cancellationToken)
        => Ok(ResponseMapper.ToResponse(await getRoadtripHandler.HandleAsync(new(currentUser.UserId), cancellationToken)));

    [HttpPut]
    public async Task<ActionResult<RoadtripResponse>> ReplaceRoadtripAsync(
        [FromBody] ReplaceRoadtripRequest request,
        CancellationToken cancellationToken)
        => Ok(ResponseMapper.ToResponse(await replaceRoadtripHandler.HandleAsync(new(currentUser.UserId, request.CountryCodes), cancellationToken)));

    [HttpPost("countries")]
    public async Task<ActionResult<RoadtripResponse>> AddCountryAsync(
        [FromBody] AddCountryToRoadtripRequest request,
        CancellationToken cancellationToken)
        => Ok(ResponseMapper.ToResponse(await addCountryHandler.HandleAsync(new(currentUser.UserId, request.CountryCode), cancellationToken)));

    [HttpDelete("countries/{countryCode}")]
    public async Task<IActionResult> RemoveCountryAsync(
        [FromRoute] string countryCode,
        CancellationToken cancellationToken)
    {
        await removeCountryHandler.HandleAsync(new(currentUser.UserId, countryCode), cancellationToken);
        return NoContent();
    }
}
