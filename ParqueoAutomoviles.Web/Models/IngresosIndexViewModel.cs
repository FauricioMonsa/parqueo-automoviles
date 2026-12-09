using ParqueoAutomoviles.Model;

namespace ParqueoAutomoviles.Web.Models;

public sealed class IngresosIndexViewModel
{
    public long? ParkingId { get; set; }

    public bool SoloDentro { get; set; }

    public IReadOnlyList<Prqparqueo> Parqueos { get; set; } = Array.Empty<Prqparqueo>();

    public IReadOnlyList<IngresoFilaViewModel> Ingresos { get; set; } = Array.Empty<IngresoFilaViewModel>();
}

public sealed class IngresoFilaViewModel
{
    public long Id { get; init; }

    public string Vehiculo { get; init; } = string.Empty;

    public DateTime Entrada { get; init; }

    public DateTime? Salida { get; init; }

    public decimal Monto { get; init; }
}
