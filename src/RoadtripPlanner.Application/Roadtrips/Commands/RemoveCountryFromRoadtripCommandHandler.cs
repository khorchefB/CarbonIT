namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed class RemoveCountryFromRoadtripCommandHandler(IRoadtripRepository roadtripRepository)
    : ICommandHandler<RemoveCountryFromRoadtripCommand, bool>
{
    public async Task<bool> HandleAsync(RemoveCountryFromRoadtripCommand command, CancellationToken cancellationToken)
    {
        var countryCode = new CountryCode(command.CountryCode);
        var roadtrip = await roadtripRepository.GetAsync(command.UserId, cancellationToken);
        if (roadtrip is null || !roadtrip.RemoveCountry(countryCode)) return false;
        await roadtripRepository.SaveAsync(roadtrip, cancellationToken);
        return true;
    }
}
