using System.Text.Json;
using RoadtripPlanner.Infrastructure.Persistence.Entities;
using RoadtripPlanner.Infrastructure.Seeding.Dto;

namespace RoadtripPlanner.Infrastructure.Seeding;

public sealed class CountriesSeeder(RoadtripDbContext dbContext)
{
    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Countries.AnyAsync(cancellationToken))
            return;

        var importedCountries = await LoadCountriesAsync(cancellationToken);

        var countries = importedCountries.Select(country => new Country
        {
            CountryCode = country.CountryCode,
            CommonName = country.Name.CommonName,
            Capitals = country.Capitals,
            Region = country.Region,
            Population = country.Population,
            FlagUrl = country.Flag.ImageUrl
        });

        dbContext.Countries.AddRange(countries);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<CountryImport[]> LoadCountriesAsync(
        CancellationToken cancellationToken)
    {
        await using var stream = typeof(CountriesSeeder).Assembly
            .GetManifestResourceStream(
                "RoadtripPlanner.Infrastructure.Seeding.countries.json");

        return (await JsonSerializer.DeserializeAsync<CountryImport[]>(
            stream!,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken))!;
    }
}
