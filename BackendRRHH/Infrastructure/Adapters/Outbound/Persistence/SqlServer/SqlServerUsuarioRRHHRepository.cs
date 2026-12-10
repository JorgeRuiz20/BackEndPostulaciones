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
}
