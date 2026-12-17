using RoadtripPlanner.Api.Contracts.Responses;

namespace RoadtripPlanner.Api.Contracts;

internal static class ResponseMapper
{
    public static PaginatedResultDto<CountryResponse> ToResponse(
        PaginatedResultDto<CountryDto> countries) => new(
            countries.Items.Select(country => new CountryResponse(
                new CountryNameResponse(country.CommonName), country.CountryCode,
                country.Capitals, country.Region, country.Population, country.FlagUrl)).ToArray(),
            countries.Page, countries.PageSize, countries.TotalCount);

    public static RoadtripResponse ToResponse(RoadtripDto roadtrip) => new(
        roadtrip.Countries.Select(country => new RoadtripCountryResponse(
            country.CountryCode, country.Position)).ToArray());
}
