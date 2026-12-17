namespace RoadtripPlanner.Api.Contracts;

internal static class ResponseMapper
{
    public static PaginatedResultDto<CountryResponseDto> ToResponse(
        PaginatedResultDto<CountryDto> countries) => new(
            countries.Items.Select(country => new CountryResponseDto(
                new CountryNameResponseDto(country.CommonName), country.CountryCode,
                country.Capitals, country.Region, country.Population, country.FlagUrl)).ToArray(),
            countries.Page, countries.PageSize, countries.TotalCount);

    public static RoadtripResponseDto ToResponse(RoadtripDto roadtrip) => new(
        roadtrip.Countries.Select(country => new RoadtripCountryResponseDto(
            country.CountryCode, country.Position)).ToArray());
}
