namespace ParqueoAutomoviles.Model;

public partial class PrqUsuarioRol
{
    public long UsuarioId { get; set; }

    public long RolId { get; set; }

    public virtual PrqUsuario Usuario { get; set; } = null!;

    public virtual PrqRol Rol { get; set; } = null!;
}
