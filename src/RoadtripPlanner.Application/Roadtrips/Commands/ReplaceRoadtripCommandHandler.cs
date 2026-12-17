using RoadtripPlanner.Application.Roadtrips;

namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed class ReplaceRoadtripCommandHandler(IRoadtripRepository roadtripRepository, ICountryRepository countryRepository)
    : ICommandHandler<ReplaceRoadtripCommand, RoadtripDto>
{
    public async Task<RoadtripDto> HandleAsync(ReplaceRoadtripCommand command, CancellationToken cancellationToken)
    {
        var countryCodes = command.CountryCodes.Select(countryCode => new CountryCode(countryCode)).ToArray();
        var snapshot = await roadtripRepository.GetAsync(command.UserId, cancellationToken);
        var roadtrip = new Roadtrip(command.UserId);
        roadtrip.ReplaceCountries(countryCodes);
        await CountryValidation.EnsureCountriesExistAsync(countryRepository, countryCodes, cancellationToken);
        await roadtripRepository.SaveAsync(roadtrip, snapshot?.Version, cancellationToken);
        return RoadtripMapper.ToDto(roadtrip);
    }
}
