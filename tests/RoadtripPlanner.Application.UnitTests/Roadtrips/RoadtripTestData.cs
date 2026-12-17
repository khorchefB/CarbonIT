using RoadtripPlanner.Domain.Countries;
using RoadtripPlanner.Domain.Roadtrips;

namespace RoadtripPlanner.Application.UnitTests.Roadtrips;

internal static class RoadtripTestData
{
    internal static Roadtrip CreateRoadtrip(params string[] countryCodes)
    {
        var roadtrip = new Roadtrip(DefaultUserId);
        roadtrip.ReplaceCountries(countryCodes.Select(countryCode => new CountryCode(countryCode)));
        return roadtrip;
    }
}
