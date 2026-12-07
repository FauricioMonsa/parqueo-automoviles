using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.Api.Models;

namespace ParqueoAutomoviles.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class StatisticsController(
    IPrqIngresoAutomovilesRepository ingresosRepository,
    IPrqParqueoRepository parqueosRepository) : ControllerBase
{
    [HttpGet("hourly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HourlyStatisticsResponse>> GetHourly(
        [FromQuery] int? parkingId,
        [FromQuery] string? date,
        [FromQuery] bool? isEntry,
        CancellationToken cancellationToken)
    {
        if (!parkingId.HasValue || parkingId.Value <= 0)
        {
            return BadRequest(new { message = "parkingId debe ser un entero positivo." });
        }

        if (!DateOnly.TryParseExact(
                date,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            return BadRequest(new { message = "date debe tener el formato yyyy-MM-dd." });
        }

        if (!isEntry.HasValue)
        {
            return BadRequest(new { message = "isEntry debe ser true o false." });
        }

        var parking = await parqueosRepository.GetByIdAsync(parkingId.Value, cancellationToken);
        if (parking is null)
        {
            return BadRequest(new { message = "El parkingId no corresponde a un parqueo existente." });
        }

        var statistics = await ingresosRepository.GetHourlyStatsAsync(
            parkingId.Value,
            parsedDate.ToDateTime(TimeOnly.MinValue),
            isEntry.Value);

        var total = new int[24];
        var sedan = new int[24];
        var fourByFour = new int[24];
        var moto = new int[24];

        foreach (var statistic in statistics)
        {
            total[statistic.Hour] += statistic.Count;
            switch (statistic.VehicleType)
            {
                case "sedan":
                    sedan[statistic.Hour] += statistic.Count;
                    break;
                case "4x4":
                    fourByFour[statistic.Hour] += statistic.Count;
                    break;
                case "moto":
                    moto[statistic.Hour] += statistic.Count;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Tipo de automóvil desconocido en estadísticas: {statistic.VehicleType}.");
            }
        }

        return Ok(new HourlyStatisticsResponse(
            Enumerable.Range(0, 24).ToArray(),
            total,
            sedan,
            fourByFour,
            moto));
    }
}
