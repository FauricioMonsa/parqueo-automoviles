namespace ParqueoAutomoviles.Api.Models;

/// <summary>Hourly vehicle totals formatted for the statistics charts.</summary>
public sealed record HourlyStatisticsResponse(
    int[] Hours,
    int[] Total,
    int[] Sedan,
    int[] FourByFour,
    int[] Moto);
