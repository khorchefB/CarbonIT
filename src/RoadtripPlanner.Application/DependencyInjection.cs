namespace RoadtripPlanner.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetCountriesQuery, PaginatedResultDto<CountryDto>>, GetCountriesQueryHandler>();
        services.AddScoped<IQueryHandler<GetRoadtripQuery, RoadtripDto>, GetRoadtripQueryHandler>();
        services.AddScoped<ICommandHandler<ReplaceRoadtripCommand, RoadtripDto>, ReplaceRoadtripCommandHandler>();
        services.AddScoped<ICommandHandler<AddCountryToRoadtripCommand, RoadtripDto>, AddCountryToRoadtripCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveCountryFromRoadtripCommand, bool>, RemoveCountryFromRoadtripCommandHandler>();

        return services;
    }
}
