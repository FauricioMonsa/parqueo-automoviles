using Microsoft.EntityFrameworkCore;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.BusinessLogic.Models;
using ParqueoAutomoviles.Model;

namespace ParqueoAutomoviles.BusinessLogic.Repositories;

public sealed class EfCorePrqIngresoAutomovilesRepository(ParqueoAutomovilesContext context)
    : EfCoreRepository<PrqingresoAutomovile>(context), IPrqIngresoAutomovilesRepository
{
    public Task<decimal?> GetPricePerHourByParkingAsync(long parkingId, CancellationToken cancellationToken = default) =>
        Context.Prqparqueos.AsNoTracking()
            .Where(parking => parking.Id == parkingId)
            .Select(parking => (decimal?)parking.PricePerHour)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PrqingresoAutomovileCustomAttributes?> GetByIdWithDetailsAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var entry = await QueryEntries()
            .FirstOrDefaultAsync(item => item.Consecutive == id, cancellationToken);
        return entry is null ? null : ToCustomAttributes(entry);
    }

    public async Task<IReadOnlyList<PrqingresoAutomovileCustomAttributes>> GetByCarIdAsync(
        long carId,
        CancellationToken cancellationToken = default)
    {
        var entries = await QueryEntries()
            .Where(entry => entry.CarId == carId)
            .OrderBy(entry => entry.EntryDatetime)
            .ToListAsync(cancellationToken);
        return entries.Select(ToCustomAttributes).ToList();
    }

    public async Task<IReadOnlyList<PrqingresoAutomovileCustomAttributes>> GetAllAsync(
        PRQTipoAutomovil? type = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? provinceName = null,
        CancellationToken cancellationToken = default)
    {
        ValidateOptionalDateRange(fromDate, toDate);
        var query = QueryEntries();
        if (type.HasValue)
        {
            query = query.Where(entry => entry.Car.Type == type.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(entry => entry.EntryDatetime >= fromDate.Value && entry.EntryDatetime <= toDate!.Value);
        }

        if (!string.IsNullOrWhiteSpace(provinceName))
        {
            query = query.Where(entry => EF.Functions.ILike(entry.Parking.ProvinceName, $"%{provinceName}%"));
        }

        var entries = await query.OrderBy(entry => entry.EntryDatetime).ToListAsync(cancellationToken);
        return entries.Select(ToCustomAttributes).ToList();
    }

    public async Task<IReadOnlyList<PrqingresoAutomovileCustomAttributes>> GetByTypeAndDateRangeAsync(
        PRQTipoAutomovil type,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        ValidateDateRange(from, to);
        return await GetAllAsync(type, from, to, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<PrqingresoAutomovileCustomAttributes>> GetByProvinceAndDateRangeAsync(
        string provinceName,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        ValidateDateRange(from, to);
        ArgumentNullException.ThrowIfNull(provinceName);
        return await GetAllAsync(fromDate: from, toDate: to, provinceName: provinceName, cancellationToken: cancellationToken);
    }

    public async Task<IEnumerable<HourlyVehicleStatsDto>> GetHourlyStatsAsync(
        int parkingId,
        DateTime date,
        bool isEntry)
    {
        var startOfDay = date.Date;
        var startOfNextDay = startOfDay.AddDays(1);

        if (isEntry)
        {
            var groups = await Context.PrqingresoAutomoviles.AsNoTracking()
                .Where(entry => entry.ParkingId == parkingId
                    && entry.EntryDatetime >= startOfDay
                    && entry.EntryDatetime < startOfNextDay)
                .GroupBy(entry => new { Hour = entry.EntryDatetime.Hour, entry.Car.Type })
                .Select(group => new { group.Key.Hour, group.Key.Type, Count = group.Count() })
                .ToListAsync();

            return groups
                .Select(group => new HourlyVehicleStatsDto(group.Hour, ToVehicleTypeName(group.Type), group.Count))
                .OrderBy(stats => stats.Hour)
                .ThenBy(stats => stats.VehicleType, StringComparer.Ordinal)
                .ToList();
        }

        var exitGroups = await Context.PrqingresoAutomoviles.AsNoTracking()
            .Where(entry => entry.ParkingId == parkingId
                && entry.ExitDatetime.HasValue
                && entry.ExitDatetime.Value >= startOfDay
                && entry.ExitDatetime.Value < startOfNextDay)
            .GroupBy(entry => new { Hour = entry.ExitDatetime!.Value.Hour, entry.Car.Type })
            .Select(group => new { group.Key.Hour, group.Key.Type, Count = group.Count() })
            .ToListAsync();

        return exitGroups
            .Select(group => new HourlyVehicleStatsDto(group.Hour, ToVehicleTypeName(group.Type), group.Count))
            .OrderBy(stats => stats.Hour)
            .ThenBy(stats => stats.VehicleType, StringComparer.Ordinal)
            .ToList();
    }

    private IQueryable<PrqingresoAutomovile> QueryEntries() =>
        Context.PrqingresoAutomoviles.AsNoTracking()
            .Include(entry => entry.Car)
            .Include(entry => entry.Parking);

    private static string ToVehicleTypeName(PRQTipoAutomovil type) => type switch
    {
        PRQTipoAutomovil.Sedan => "sedan",
        PRQTipoAutomovil.CuatroX4 => "4x4",
        PRQTipoAutomovil.Moto => "moto",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de automóvil no válido.")
    };

    private static PrqingresoAutomovileCustomAttributes ToCustomAttributes(PrqingresoAutomovile entry) => new()
    {
        Consecutive = entry.Consecutive,
        ParkingId = entry.ParkingId,
        CarId = entry.CarId,
        EntryDatetime = entry.EntryDatetime,
        ExitDatetime = entry.ExitDatetime,
        Car = entry.Car,
        Parking = entry.Parking
    };

    private static void ValidateOptionalDateRange(DateTime? from, DateTime? to)
    {
        if (from.HasValue != to.HasValue)
        {
            throw new ArgumentException("Debe indicar tanto la fecha inicial como la fecha final.");
        }

        if (from.HasValue)
        {
            ValidateDateRange(from.Value, to!.Value);
        }
    }

    private static void ValidateDateRange(DateTime from, DateTime to)
    {
        if (from > to)
        {
            throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");
        }
    }
}
