namespace RoadtripPlanner.Application.Roadtrips.Queries;
public sealed class GetRoadtripQueryHandler(IRoadtripRepository roadtripRepository)
    : IQueryHandler<GetRoadtripQuery, RoadtripDto>
{
    public Task<RoadtripDto> HandleAsync(GetRoadtripQuery query, CancellationToken cancellationToken)
        => roadtripRepository.GetRoadtripDtoAsync(query.UserId, cancellationToken);
}
