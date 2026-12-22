using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class SqlServerPostulanteRepository : IPostulanteRepository
{
    public async Task<bool> CerrarSesionYPausarAsync(Guid id, Guid? evaluacionId, string? respuestas)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var p = await _context.Postulantes.FirstOrDefaultAsync(x => x.Id == id && x.Activo);
        if (p == null) return false;
        var pruebas = await _context.EvaluacionesAsignadas.Where(x => x.PostulanteId == id && x.Estado == Domain.Enums.EstadoEvaluacion.EnCurso).ToListAsync();
        var ahora = DateTime.UtcNow;
        if (evaluacionId.HasValue && respuestas != null)
        {
            var actual = pruebas.FirstOrDefault(x => x.Id == evaluacionId.Value);
            if (actual == null) return false;
            // Una respuesta recibida fuera de tiempo no reemplaza el último avance válido.
            // El vencimiento no debe impedir invalidar la sesión.
            if (!actual.EstaVencida) actual.RespuestasJson = respuestas;
        }
        foreach (var prueba in pruebas)
            if (prueba.FechaPausa == null) prueba.FechaPausa = ahora;
        // Invalida el JWT anterior sin descartar la contraseña vigente.
        p.TokenAcceso = Guid.NewGuid().ToString("N");
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }
    private readonly EvaluacionesDbContext _context;

    public SqlServerPostulanteRepository(EvaluacionesDbContext context)
    {
        _context = context;
    }

    public async Task<List<Postulante>> ObtenerTodosAsync()
    {
        return await _context.Postulantes
            .Include(p => p.CambioPuesto)
            .AsNoTracking()
            .Where(p => p.Activo)
            .OrderByDescending(p => p.FechaCreacion)
            .ThenByDescending(p => p.Id)
            .ToListAsync();
    }

    public async Task<Postulante?> ObtenerPorIdAsync(Guid id)
    {
        return await _context.Postulantes
            .Include(p => p.CambioPuesto)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo);
    }

    public async Task<Postulante?> ObtenerPorDniAsync(string dni)
    {
        return await _context.Postulantes
            .Include(p => p.CambioPuesto)
            .Where(p => p.Dni == dni && p.Activo)
            .OrderByDescending(p => !p.Password.StartsWith("BLOQUEADO-"))
            .ThenByDescending(p => p.FechaCreacion)
            .FirstOrDefaultAsync();
    }

    public async Task<Postulante?> ObtenerPorDniYModalidadAsync(string dni, string modalidad)
    {
        return await _context.Postulantes
            .Include(p => p.CambioPuesto)
            .FirstOrDefaultAsync(p => p.Dni == dni && p.Modalidad == modalidad && p.Activo);
    }

    public async Task<Postulante?> ObtenerPorTokenAsync(string token)
    {
        return await _context.Postulantes
            .Include(p => p.CambioPuesto)
            .FirstOrDefaultAsync(p => p.TokenAcceso == token && p.Activo);
    }

    public async Task CrearAsync(Postulante postulante)
    {
        await _context.Postulantes.AddAsync(postulante);
        await _context.SaveChangesAsync();
    }

    public async Task CrearConEvaluacionesAsync(Postulante postulante, IReadOnlyCollection<EvaluacionAsignada> evaluaciones)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        _context.Postulantes.Add(postulante);
        _context.EvaluacionesAsignadas.AddRange(evaluaciones);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task ActualizarAsync(Postulante postulante)
    {
        _context.Postulantes.Update(postulante);
        await _context.SaveChangesAsync();
    }

    public async Task EliminarAsync(Guid id)
    {
        var postulante = await _context.Postulantes.FindAsync(id);
        if (postulante != null)
        {
            postulante.Activo = false;
            await _context.SaveChangesAsync();
        }
    }

    public async Task GuardarCvAsync(PostulanteCv cv)
    {
        var existente = await _context.PostulantesCv.FirstOrDefaultAsync(x => x.PostulanteId == cv.PostulanteId);
        if (existente == null)
        {
            _context.PostulantesCv.Add(cv);
        }
        else
        {
            existente.NombreArchivo = cv.NombreArchivo;
            existente.TipoMime = cv.TipoMime;
            existente.TamanoBytes = cv.TamanoBytes;
            existente.Contenido = cv.Contenido;
            existente.FechaSubida = cv.FechaSubida;
        }
        await _context.SaveChangesAsync();
    }

    public async Task<PostulanteCv?> ObtenerCvPorPostulanteIdAsync(Guid postulanteId)
    {
        return await _context.PostulantesCv.AsNoTracking().FirstOrDefaultAsync(x => x.PostulanteId == postulanteId);
    }

    public async Task<Dictionary<Guid, string>> ObtenerNombresCvAsync()
    {
        return await _context.PostulantesCv
            .AsNoTracking()
            .Select(x => new { x.PostulanteId, x.NombreArchivo })
            .ToDictionaryAsync(x => x.PostulanteId, x => x.NombreArchivo);
    }
}
