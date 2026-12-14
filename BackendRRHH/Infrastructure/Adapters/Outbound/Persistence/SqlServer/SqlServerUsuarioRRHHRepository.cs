using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class SqlServerUsuarioRRHHRepository : IUsuarioRRHHRepository
{
    private readonly EvaluacionesDbContext _context;

    public SqlServerUsuarioRRHHRepository(EvaluacionesDbContext context)
    {
        _context = context;
    }

    public async Task<UsuarioRRHH?> ObtenerPorUsernameAsync(string username)
    {
        var norm = username.Trim().ToLowerInvariant();
        return await _context.UsuariosRRHH
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == norm);
    }

    public async Task<UsuarioRRHH?> ObtenerPorIdAsync(Guid id) =>
        await _context.UsuariosRRHH.FirstOrDefaultAsync(u => u.Id == id);

    public async Task<List<UsuarioRRHH>> ObtenerTodosAsync() =>
        await _context.UsuariosRRHH.AsNoTracking().OrderBy(u => u.Rol).ThenBy(u => u.Nombres).ToListAsync();

    public async Task<UsuarioRRHH> CrearAsync(UsuarioRRHH usuario)
    {
        _context.UsuariosRRHH.Add(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }

    public async Task ActualizarAsync(UsuarioRRHH usuario)
    {
        _context.UsuariosRRHH.Update(usuario);
        await _context.SaveChangesAsync();
    }

    public async Task EliminarAsync(Guid id)
    {
        var u = await _context.UsuariosRRHH.FirstOrDefaultAsync(x => x.Id == id);
        if (u != null)
        {
            _context.UsuariosRRHH.Remove(u);
            await _context.SaveChangesAsync();
        }
    }
}
