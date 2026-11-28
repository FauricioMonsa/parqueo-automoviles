using Microsoft.AspNetCore.Mvc;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.Model;

namespace ParqueoAutomoviles.Web.Controllers;

public sealed class StatisticsController(
    IPrqIngresoAutomovilesRepository ingresosRepository,
    IPrqParqueoRepository parqueosRepository) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var parkings = await parqueosRepository.GetAllAsync(cancellationToken: cancellationToken);
        var provinces = parkings
            .Select(parking => parking.ProvinceName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(province => province)
            .ToList();

        return View(provinces);
    }

    [HttpGet]
    public async Task<IActionResult> ParkingsByProvince(string? province, CancellationToken cancellationToken)
    {
        var parkings = await parqueosRepository.GetAllAsync(
            provinceName: string.IsNullOrWhiteSpace(province) ? null : province,
            cancellationToken: cancellationToken);

        var result = parkings
            .Where(parking => string.IsNullOrWhiteSpace(province)
                || string.Equals(parking.ProvinceName, province, StringComparison.OrdinalIgnoreCase))
            .OrderBy(parking => parking.Name)
            .Select(parking => new { parking.Id, parking.Name });

        return Json(result);
    }

    [HttpGet]
    public async Task<IActionResult> CarsByEntryHour(
        DateOnly? date,
        string? province,
        long? parkingId,
        CancellationToken cancellationToken)
    {
        if (!date.HasValue)
        {
            return BadRequest(new { message = "Seleccione una fecha." });
        }

        if (parkingId.HasValue)
        {
            var parking = await parqueosRepository.GetByIdAsync(parkingId.Value, cancellationToken);
            if (parking is null)
            {
                return NotFound(new { message = "No se encontró el parqueo seleccionado." });
            }

            if (!string.IsNullOrWhiteSpace(province)
                && !string.Equals(parking.ProvinceName, province, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "El parqueo no pertenece a la provincia seleccionada." });
            }
        }

        var fromDate = date.Value.ToDateTime(TimeOnly.MinValue);
        var toDate = date.Value.ToDateTime(TimeOnly.MaxValue);
        var entries = await ingresosRepository.GetAllAsync(
            fromDate: fromDate,
            toDate: toDate,
            provinceName: string.IsNullOrWhiteSpace(province) ? null : province,
            cancellationToken: cancellationToken);

        var filteredEntries = entries
            .Where(entry =>
                (string.IsNullOrWhiteSpace(province)
                    || string.Equals(entry.Parking.ProvinceName, province, StringComparison.OrdinalIgnoreCase))
                && (!parkingId.HasValue || entry.ParkingId == parkingId.Value))
            .ToList();

        var totals = new int[24];
        var sedanTotals = new int[24];
        var fourByFourTotals = new int[24];
        var motorcycleTotals = new int[24];

        foreach (var entry in filteredEntries)
        {
            var hour = entry.EntryDatetime.Hour;
            totals[hour]++;
            switch (entry.Car.Type)
            {
                case PRQTipoAutomovil.Sedan:
                    sedanTotals[hour]++;
                    break;
                case PRQTipoAutomovil.CuatroX4:
                    fourByFourTotals[hour]++;
                    break;
                case PRQTipoAutomovil.Moto:
                    motorcycleTotals[hour]++;
                    break;
            }
        }

        var isToday = date.Value == DateOnly.FromDateTime(DateTime.Today);
        var lastHour = isToday ? DateTime.Now.Hour : 23;
        var hours = Enumerable.Range(0, lastHour + 1).ToArray();

        return Json(new
        {
            hours,
            totals = hours.Select(hour => totals[hour]),
            sedans = hours.Select(hour => sedanTotals[hour]),
            fourByFours = hours.Select(hour => fourByFourTotals[hour]),
            motorcycles = hours.Select(hour => motorcycleTotals[hour]),
            isToday
        });
    }
}
