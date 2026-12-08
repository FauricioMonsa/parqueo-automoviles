namespace ParqueoAutomoviles.Model;

public partial class PrqRol
{
    public long Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public virtual ICollection<PrqUsuarioRol> UsuarioRoles { get; set; } = new List<PrqUsuarioRol>();
}
