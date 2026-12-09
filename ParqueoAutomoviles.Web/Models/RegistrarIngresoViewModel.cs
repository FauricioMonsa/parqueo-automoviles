using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ParqueoAutomoviles.Web.Models;

public sealed class RegistrarIngresoViewModel
{
    [Range(1, long.MaxValue, ErrorMessage = "Seleccione un parqueo.")]
    public long ParkingId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Seleccione un automóvil.")]
    public long CarId { get; set; }

    [Required(ErrorMessage = "Indique la fecha y hora de ingreso.")]
    public DateTime EntryDatetime { get; set; } = DateTime.Now;

    public IReadOnlyList<SelectListItem> Parqueos { get; set; } = Array.Empty<SelectListItem>();

    public IReadOnlyList<SelectListItem> Automoviles { get; set; } = Array.Empty<SelectListItem>();
}
