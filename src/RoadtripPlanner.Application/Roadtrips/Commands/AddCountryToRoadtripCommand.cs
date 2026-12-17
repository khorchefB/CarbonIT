namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed record AddCountryToRoadtripCommand(string UserId, string CountryCode) : ICommand<RoadtripDto>;
