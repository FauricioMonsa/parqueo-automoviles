using ParqueoAutomoviles.Model;

namespace ParqueoAutomoviles.BusinessLogic.Contracts;

public interface IPrqUsuarioRepository
{
    Task<PrqUsuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<PrqUsuario> GetOrCreateAsync(
        string email,
        string nombre,
        string proveedor,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRoleNamesAsync(int usuarioId, CancellationToken cancellationToken = default);
}
