namespace RoadtripPlanner.Application.Roadtrips;

internal static class RoadtripMapper
{
    public static RoadtripDto ToDto(Roadtrip roadtrip) => new(
        roadtrip.Countries.Select((countryCode, index) =>
            new RoadtripCountryDto(countryCode.Value, index + 1)).ToArray());
}
