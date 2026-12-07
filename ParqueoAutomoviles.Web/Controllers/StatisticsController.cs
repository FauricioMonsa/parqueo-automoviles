using Microsoft.AspNetCore.Mvc;
using ParqueoAutomoviles.BusinessLogic.Contracts;

namespace ParqueoAutomoviles.Web.Controllers;

public sealed class StatisticsController(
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
}
