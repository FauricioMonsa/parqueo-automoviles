namespace ParqueoAutomoviles.Model;

public partial class PrqUsuario
{
    public long Id { get; set; }

    public string Email { get; set; } = null!;

    public string? Nombre { get; set; }

    public string? Proveedor { get; set; }

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<PrqUsuarioRol> UsuarioRoles { get; set; } = new List<PrqUsuarioRol>();
}
