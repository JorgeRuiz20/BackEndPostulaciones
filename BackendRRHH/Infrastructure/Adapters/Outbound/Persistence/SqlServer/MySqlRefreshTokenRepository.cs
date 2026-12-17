using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class MySqlRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly EvaluacionesDbContext _context;

    public MySqlRefreshTokenRepository(EvaluacionesDbContext context)
    {
        _context = context;
    }

    public async Task CrearAsync(RefreshToken token)
    {
        _context.RefreshTokens.Add(token);
        await _context.SaveChangesAsync();
    }

    public Task<RefreshToken?> ObtenerPorHashAsync(string tokenHash) =>
        _context.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash);

    public Task<RefreshToken?> ObtenerPorIdAsync(Guid id) =>
        _context.RefreshTokens.FirstOrDefaultAsync(x => x.Id == id);

    public Task<List<RefreshToken>> ObtenerActivosPorUsuarioAsync(Guid userId, string userType) =>
        _context.RefreshTokens
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.UserType == userType && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

    public async Task ActualizarAsync(RefreshToken token)
    {
        _context.RefreshTokens.Update(token);
        await _context.SaveChangesAsync();
    }

    public async Task RevocarFamiliaAsync(Guid familyId, DateTime revocadoEn)
    {
        var activos = await _context.RefreshTokens
            .Where(x => x.FamilyId == familyId && x.RevokedAt == null)
            .ToListAsync();
        if (activos.Count == 0) return;
        foreach (var t in activos) t.RevokedAt = revocadoEn;
        await _context.SaveChangesAsync();
    }

    public async Task RevocarTodosPorUsuarioAsync(Guid userId, string userType, DateTime revocadoEn, string? hashExcluido = null)
    {
        var query = _context.RefreshTokens
            .Where(x => x.UserId == userId && x.UserType == userType && x.RevokedAt == null);
        if (!string.IsNullOrEmpty(hashExcluido))
            query = query.Where(x => x.TokenHash != hashExcluido);

        var activos = await query.ToListAsync();
        if (activos.Count == 0) return;
        foreach (var t in activos) t.RevokedAt = revocadoEn;
        await _context.SaveChangesAsync();
    }
}
