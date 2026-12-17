namespace RoadtripPlanner.Application.Roadtrips.Commands;
internal static class CountryValidation
{
    public static async Task EnsureCountriesExistAsync(ICountryRepository countryRepository, IReadOnlyCollection<CountryCode> countryCodes, CancellationToken cancellationToken)
    {
        if (countryCodes.Count == 0) return;
        var existingCountryCodes = await countryRepository.FindExistingCountryCodesAsync(countryCodes, cancellationToken);
        var unknownCountryCodes = countryCodes.Except(existingCountryCodes).Select(countryCode => countryCode.Value).ToArray();
        if (unknownCountryCodes.Length != 0) throw new UnknownCountriesException(unknownCountryCodes);
    }
}
