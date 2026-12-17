using System.Text.Json;
using RoadtripPlanner.Infrastructure.Seeding.Dto;

namespace RoadtripPlanner.Infrastructure.Seeding;
public sealed class CountriesSeeder(RoadtripDbContext dbContext)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var assembly = typeof(CountriesSeeder).Assembly;
        await using var stream = assembly.GetManifestResourceStream("RoadtripPlanner.Infrastructure.Seeding.countries.json")
            ?? throw new InvalidOperationException("Embedded country catalogue missing.");
        var importedCountries = await JsonSerializer.DeserializeAsync<CountryImport[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken)
            ?? throw new InvalidOperationException("Invalid country catalogue.");
        //var countryCodes = importedCountries.Select(country => new CountryCode(country.CountryCode).Value).ToArray();
        //if (importedCountries.Length != 50 || countryCodes.Distinct().Count() != 50) throw new InvalidOperationException("Expected 50 distinct countries.");
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        // Deterministic ordering also avoids deadlocks if two initializers start simultaneously.
        foreach (var importedCountry in importedCountries.OrderBy(country => country.CountryCode, StringComparer.Ordinal))
        {
            var countryCode = new CountryCode(importedCountry.CountryCode).Value;
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO countries (cca3, common_name, capitals, region, population, flag_url)
                VALUES ({countryCode}, {importedCountry.Name.CommonName}, {importedCountry.Capitals}, {importedCountry.Region}, {importedCountry.Population}, {importedCountry.Flag.ImageUrl})
                ON CONFLICT (cca3) DO NOTHING
                """, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
