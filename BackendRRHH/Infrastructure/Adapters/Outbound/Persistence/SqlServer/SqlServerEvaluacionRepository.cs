using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class SqlServerEvaluacionRepository : IEvaluacionRepository
{
    private readonly EvaluacionesDbContext _context;

    public SqlServerEvaluacionRepository(EvaluacionesDbContext context)
    {
        _context = context;
    }

    public async Task<List<EvaluacionAsignada>> ObtenerPorPostulanteIdAsync(Guid postulanteId)
    {
        return await _context.EvaluacionesAsignadas
            .Where(e => e.PostulanteId == postulanteId)
            .OrderBy(e => e.FechaAsignacion)
            .ToListAsync();
    }

    public async Task<EvaluacionAsignada?> ObtenerPorIdAsync(Guid id)
    {
        return await _context.EvaluacionesAsignadas
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<EvaluacionAsignada>> ObtenerTodasAsync()
    {
        return await _context.EvaluacionesAsignadas
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task CrearAsync(EvaluacionAsignada evaluacion)
    {
        await _context.EvaluacionesAsignadas.AddAsync(evaluacion);
        await _context.SaveChangesAsync();
    }

    public async Task CrearRangoAsync(IEnumerable<EvaluacionAsignada> evaluaciones)
    {
        await _context.EvaluacionesAsignadas.AddRangeAsync(evaluaciones);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> CrearSiNoExistenAsync(Guid postulanteId, IReadOnlyCollection<EvaluacionAsignada> evaluaciones)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var codigos = await _context.EvaluacionesAsignadas.Where(e => e.PostulanteId == postulanteId).Select(e => e.CodigoPrueba).ToListAsync();
        if (evaluaciones.Any(e => codigos.Contains(e.CodigoPrueba, StringComparer.OrdinalIgnoreCase)))
            return false;
        await _context.EvaluacionesAsignadas.AddRangeAsync(evaluaciones);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task ActualizarAsync(EvaluacionAsignada evaluacion)
    {
        _context.EvaluacionesAsignadas.Update(evaluacion);
        await _context.SaveChangesAsync();
    }
}
