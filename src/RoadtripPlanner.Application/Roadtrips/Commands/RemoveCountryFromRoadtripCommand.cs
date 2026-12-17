namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed record RemoveCountryFromRoadtripCommand(string UserId, string CountryCode) : ICommand<bool>;
