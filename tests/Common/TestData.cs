namespace RoadtripPlanner.Tests.Common;

internal static class TestData
{
    public const string FranceCountryCode = "FRA";
    public const string SpainCountryCode = "ESP";
    public const string ItalyCountryCode = "ITA";
    public const string PortugalCountryCode = "PRT";
    public const string GermanyCountryCode = "DEU";
    public const string SouthAfricaCountryCode = "ZAF";
    public const string AntarcticaCountryCode = "ATA";
    public const string BrazilCountryCode = "BRA";
    public const string UnknownCountryCode = "ZZZ";
    public const string LowercaseFranceCountryCode = "fra";
    public const string LowercaseSpainCountryCode = "esp";
    public const string LowercaseItalyCountryCode = "ita";
    public const string InvalidCountryCode = "F1A";
    public const int CatalogueCountryCount = 50;
    public const string DefaultUserId = "alice";
    public static readonly CancellationToken NoCancellation = CancellationToken.None;
}
