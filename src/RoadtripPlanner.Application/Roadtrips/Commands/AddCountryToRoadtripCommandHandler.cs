using RoadtripPlanner.Application.Roadtrips;

namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed class AddCountryToRoadtripCommandHandler(IRoadtripRepository roadtripRepository, ICountryRepository countryRepository)
    : ICommandHandler<AddCountryToRoadtripCommand, RoadtripDto>
{
    public async Task<RoadtripDto> HandleAsync(AddCountryToRoadtripCommand command, CancellationToken cancellationToken)
    {
        var countryCode = new CountryCode(command.CountryCode);
        var snapshot = await roadtripRepository.GetAsync(command.UserId, cancellationToken);
        var roadtrip = snapshot?.Roadtrip ?? new Roadtrip(command.UserId);
        // Validate domain on a detached aggregate, then check catalogue before persistence.
        roadtrip.AddCountry(countryCode);
        await CountryValidation.EnsureCountriesExistAsync(countryRepository, [countryCode], cancellationToken);
        await roadtripRepository.SaveAsync(roadtrip, snapshot?.Version, cancellationToken);
        return RoadtripMapper.ToDto(roadtrip);
    }
}
