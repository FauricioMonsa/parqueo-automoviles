using Microsoft.EntityFrameworkCore;
using ParqueoAutomoviles.BusinessLogic.Contracts;
using ParqueoAutomoviles.Model;

namespace ParqueoAutomoviles.BusinessLogic.Repositories;

public sealed class EfCorePrqUsuarioRepository(ParqueoAutomovilesContext context) : IPrqUsuarioRepository
{
    public Task<PrqUsuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        context.PrqUsuarios.AsNoTracking()
            .Include(user => user.UsuarioRoles)
            .ThenInclude(userRole => userRole.Rol)
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public async Task<PrqUsuario> GetOrCreateAsync(
        string email,
        string nombre,
        string proveedor,
        CancellationToken cancellationToken = default)
    {
        var existingUser = await GetByEmailAsync(email, cancellationToken);
        if (existingUser is not null)
        {
            return existingUser;
        }

        var defaultRole = await context.PrqRoles
            .SingleOrDefaultAsync(role => role.Nombre == "Solo lectura", cancellationToken);
        if (defaultRole is null)
        {
            throw new InvalidOperationException(
                "No existe el rol predeterminado 'Solo lectura'. Ejecute el script de seguridad para inicializar los roles.");
        }

        var user = new PrqUsuario
        {
            Email = email,
            Nombre = nombre,
            Proveedor = proveedor
        };
        user.UsuarioRoles.Add(new PrqUsuarioRol
        {
            Usuario = user,
            Rol = defaultRole
        });

        context.PrqUsuarios.Add(user);
        await context.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<IReadOnlyList<string>> GetRoleNamesAsync(
        int usuarioId,
        CancellationToken cancellationToken = default) =>
        await context.PrqUsuarioRoles.AsNoTracking()
            .Where(userRole => userRole.UsuarioId == usuarioId)
            .Select(userRole => userRole.Rol.Nombre)
            .OrderBy(roleName => roleName)
            .ToListAsync(cancellationToken);
}
