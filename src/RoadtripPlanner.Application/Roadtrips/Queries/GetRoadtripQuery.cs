namespace RoadtripPlanner.Application.Roadtrips.Queries;
public sealed record GetRoadtripQuery(string UserId) : IQuery<RoadtripDto>;
