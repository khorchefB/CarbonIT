namespace RoadtripPlanner.Application.Dto;

public sealed record CountryDto(
    string CommonName,
    string CountryCode,
    string[] Capitals,
    string Region,
    long Population,
    string FlagUrl);
