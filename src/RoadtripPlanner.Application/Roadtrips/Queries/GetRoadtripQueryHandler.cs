namespace RoadtripPlanner.Application.Roadtrips.Queries;
public sealed class GetRoadtripQueryHandler(IRoadtripRepository roadtripRepository)
    : IQueryHandler<GetRoadtripQuery, RoadtripDto>
{
    public async Task<RoadtripDto> HandleAsync(GetRoadtripQuery query, CancellationToken cancellationToken)
    {
        var roadtrip = await roadtripRepository.GetAsync(query.UserId, cancellationToken)
            ?? new Roadtrip(query.UserId);

        return RoadtripMapper.ToDto(roadtrip);
    }
}
