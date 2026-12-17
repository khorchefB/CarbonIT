namespace RoadtripPlanner.Application.Roadtrips.Commands;
public sealed class RemoveCountryFromRoadtripCommandHandler(IRoadtripRepository roadtripRepository)
    : ICommandHandler<RemoveCountryFromRoadtripCommand, bool>
{
    public async Task<bool> HandleAsync(RemoveCountryFromRoadtripCommand command, CancellationToken cancellationToken)
    {
        var countryCode = new CountryCode(command.CountryCode);
        var snapshot = await roadtripRepository.GetAsync(command.UserId, cancellationToken);
        if (snapshot is null || !snapshot.Roadtrip.RemoveCountry(countryCode)) return false;
        await roadtripRepository.SaveAsync(snapshot.Roadtrip, snapshot.Version, cancellationToken);
        return true;
    }
}
