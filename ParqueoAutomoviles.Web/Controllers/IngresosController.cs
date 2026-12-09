using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.Model;
using ParqueoAutomoviles.Web.Models;
using ParqueoAutomoviles.Web.Security;

namespace ParqueoAutomoviles.Web.Controllers;

[Authorize(Roles = Roles.Cajero + "," + Roles.Administrador)]
public sealed class IngresosController(
    IPrqIngresoAutomovilesRepository ingresosRepository,
    IPrqParqueoRepository parqueosRepository,
    IPrqAutomovilesRepository automovilesRepository) : Controller
{
    public async Task<IActionResult> Index(
        long? parkingId,
        bool soloDentro = false,
        CancellationToken cancellationToken = default)
    {
        var parkings = await parqueosRepository.GetAllAsync(cancellationToken: cancellationToken);
        var selectedParkingId = parkingId ?? parkings.FirstOrDefault()?.Id;
        if (selectedParkingId.HasValue && parkings.All(parking => parking.Id != selectedParkingId.Value))
        {
            return NotFound();
        }

        var model = new IngresosIndexViewModel
        {
            ParkingId = selectedParkingId,
            SoloDentro = soloDentro,
            Parqueos = parkings
        };

        if (!selectedParkingId.HasValue)
        {
            return View(model);
        }

        var entries = await ingresosRepository.GetAllAsync(cancellationToken: cancellationToken);
        var now = DateTime.Now;
        model.Ingresos = entries
            .Where(entry => entry.ParkingId == selectedParkingId.Value
                && (!soloDentro || entry.ExitDatetime is null))
            .OrderByDescending(entry => entry.EntryDatetime)
            .Select(entry => new IngresoFilaViewModel
            {
                Id = entry.Consecutive,
                Vehiculo = FormatCar(entry.Car),
                Entrada = entry.EntryDatetime,
                Salida = entry.ExitDatetime,
                Monto = CalculateCharge(
                    entry.EntryDatetime,
                    entry.ExitDatetime ?? now,
                    entry.Parking.PricePerHour).Total
            })
            .ToList();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> RegistrarIngreso(CancellationToken cancellationToken)
    {
        var model = new RegistrarIngresoViewModel();
        await PopulateIngresoOptionsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarIngreso(
        RegistrarIngresoViewModel model,
        CancellationToken cancellationToken)
    {
        var parking = await parqueosRepository.GetByIdAsync(model.ParkingId, cancellationToken);
        var car = await automovilesRepository.GetByIdAsync(model.CarId, cancellationToken);
        if (parking is null)
        {
            ModelState.AddModelError(nameof(model.ParkingId), "Seleccione un parqueo válido.");
        }
        if (car is null)
        {
            ModelState.AddModelError(nameof(model.CarId), "Seleccione un automóvil válido.");
        }

        if (model.EntryDatetime > DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.EntryDatetime), "La fecha y hora de ingreso no pueden estar en el futuro.");
        }

        if (car is not null)
        {
            var entries = await ingresosRepository.GetAllAsync(cancellationToken: cancellationToken);
            if (entries.Any(entry => entry.CarId == car.Id && entry.ExitDatetime is null))
            {
                ModelState.AddModelError(nameof(model.CarId), "El automóvil ya tiene un ingreso abierto.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateIngresoOptionsAsync(model, cancellationToken);
            return View(model);
        }

        await ingresosRepository.InsertAsync(new PrqingresoAutomovile
        {
            ParkingId = parking!.Id,
            CarId = car!.Id,
            EntryDatetime = model.EntryDatetime
        }, cancellationToken);

        return RedirectToAction(nameof(Index), new { parkingId = parking.Id });
    }

    [HttpGet]
    public async Task<IActionResult> RegistrarSalida(long id, CancellationToken cancellationToken)
    {
        var entry = await ingresosRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }
        if (entry.ExitDatetime.HasValue)
        {
            return BadRequest("Este ingreso ya tiene una salida registrada.");
        }
        if (entry.Car is null || entry.Parking is null)
        {
            return Conflict("No se encontraron los datos del automóvil o del parqueo.");
        }

        return View(CreateSalidaViewModel(entry, DateTime.Now));
    }

    [HttpPost, ActionName("RegistrarSalida")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarSalidaConfirmada(long id, CancellationToken cancellationToken)
    {
        var entry = await ingresosRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }
        if (entry.ExitDatetime.HasValue)
        {
            return BadRequest("Este ingreso ya tiene una salida registrada.");
        }
        if (entry.Car is null || entry.Parking is null)
        {
            return Conflict("No se encontraron los datos del automóvil o del parqueo.");
        }

        var exitDatetime = DateTime.Now;
        await ingresosRepository.UpdateAsync(new PrqingresoAutomovile
        {
            Consecutive = entry.Consecutive,
            ParkingId = entry.ParkingId,
            CarId = entry.CarId,
            EntryDatetime = entry.EntryDatetime,
            ExitDatetime = exitDatetime
        }, cancellationToken);

        return RedirectToAction(nameof(Comprobante), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Comprobante(long id, CancellationToken cancellationToken)
    {
        var entry = await ingresosRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }
        if (entry.ExitDatetime is null)
        {
            return NotFound();
        }
        if (entry.Car is null || entry.Parking is null)
        {
            return Conflict("No se encontraron los datos del automóvil o del parqueo.");
        }

        return View(CreateSalidaViewModel(entry, entry.ExitDatetime.Value));
    }

    private async Task PopulateIngresoOptionsAsync(
        RegistrarIngresoViewModel model,
        CancellationToken cancellationToken)
    {
        var parkings = await parqueosRepository.GetAllAsync(cancellationToken: cancellationToken);
        var cars = await automovilesRepository.GetAllAsync(cancellationToken: cancellationToken);

        model.Parqueos = parkings
            .OrderBy(parking => parking.Name)
            .Select(parking => new SelectListItem(
                $"{parking.Name} ({parking.ProvinceName})",
                parking.Id.ToString(),
                parking.Id == model.ParkingId))
            .ToList();

        model.Automoviles = cars
            .OrderBy(car => car.Manufacturer)
            .ThenBy(car => car.Id)
            .Select(car => new SelectListItem(
                $"#{car.Id} - {car.Manufacturer}, {car.Color}, {FormatType(car.Type)}",
                car.Id.ToString(),
                car.Id == model.CarId))
            .ToList();
    }

    private static RegistrarSalidaViewModel CreateSalidaViewModel(
        PrqingresoAutomovile entry,
        DateTime exitDatetime)
    {
        var charge = CalculateCharge(entry.EntryDatetime, exitDatetime, entry.Parking.PricePerHour);
        return new RegistrarSalidaViewModel
        {
            Id = entry.Consecutive,
            ParkingId = entry.ParkingId,
            Parqueo = entry.Parking.Name,
            Vehiculo = FormatCar(entry.Car),
            Entrada = entry.EntryDatetime,
            Salida = exitDatetime,
            HorasCobradas = charge.Hours,
            Total = charge.Total
        };
    }

    private static (int Hours, decimal Total) CalculateCharge(
        DateTime entryDatetime,
        DateTime exitDatetime,
        decimal pricePerHour)
    {
        var hours = Math.Max(1, (int)Math.Ceiling((exitDatetime - entryDatetime).TotalHours));
        return (hours, hours * pricePerHour);
    }

    private static string FormatCar(Prqautomovile car) =>
        $"{car.Manufacturer}, {car.Color}, {FormatType(car.Type)}";

    private static string FormatType(PRQTipoAutomovil type) =>
        type == PRQTipoAutomovil.CuatroX4 ? "4x4" : type.ToString();
}
