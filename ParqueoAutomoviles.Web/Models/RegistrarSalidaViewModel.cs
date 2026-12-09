namespace ParqueoAutomoviles.Web.Models;

public sealed class RegistrarSalidaViewModel
{
    public long Id { get; init; }

    public long ParkingId { get; init; }

    public string Parqueo { get; init; } = string.Empty;

    public string Vehiculo { get; init; } = string.Empty;

    public DateTime Entrada { get; init; }

    public DateTime Salida { get; init; }

    public int HorasCobradas { get; init; }

    public decimal Total { get; init; }
}
