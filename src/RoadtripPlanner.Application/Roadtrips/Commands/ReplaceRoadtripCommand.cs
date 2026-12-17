namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed record ReplaceRoadtripCommand(string UserId, IReadOnlyList<string> CountryCodes) : ICommand<RoadtripDto>;
