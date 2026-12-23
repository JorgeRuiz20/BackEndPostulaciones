using System.Text.Json;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class MySqlCatalogoAreasPuestosRepository : ICatalogoAreasPuestosRepository
{
    private readonly EvaluacionesDbContext _db;

    public MySqlCatalogoAreasPuestosRepository(EvaluacionesDbContext db)
    {
        _db = db;
    }

    private sealed class EntradaCatalogo
    {
        public EntradaCatalogo() { }
        public string Area { get; set; } = string.Empty;
        public string Puesto { get; set; } = string.Empty;
    }

    public async Task<CatalogoAreasPuestosDto> ObtenerCatalogoAsync()
    {
        // El archivo contiene únicamente áreas y puestos, nunca datos de trabajadores.
        var assembly = typeof(MySqlCatalogoAreasPuestosRepository).Assembly;
        await using var stream = assembly.GetManifestResourceStream("BackendRRHH.Data.catalogo-perfiles.json")
            ?? throw new InvalidOperationException("No se encontró el catálogo de áreas y puestos.");
        var entradas = await JsonSerializer.DeserializeAsync<List<EntradaCatalogo>>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

        var areas = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var puestos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Agregar(string? area, string? puesto)
        {
            var a = area?.Trim();
            var p = puesto?.Trim();
            if (!string.IsNullOrEmpty(p)) puestos.Add(p);
            if (string.IsNullOrEmpty(a)) return;
            if (!areas.TryGetValue(a, out var lista)) areas[a] = lista = new(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(p)) lista.Add(p);
        }
        foreach (var entrada in entradas) Agregar(entrada.Area, entrada.Puesto);

        // Conservar los valores ya usados en expedientes, incluidos registros históricos.
        var historicos = await _db.Postulantes.AsNoTracking()
            .Select(p => new { p.AreaTrabajo, p.Puesto }).ToListAsync();
        foreach (var p in historicos) Agregar(p.AreaTrabajo, p.Puesto);
        var cambios = await _db.CambiosPuesto.AsNoTracking()
            .Select(c => new { c.AreaActual, c.PuestoActual, c.AreaDestino, c.PuestoDestino }).ToListAsync();
        foreach (var c in cambios)
        {
            Agregar(c.AreaActual, c.PuestoActual);
            Agregar(c.AreaDestino, c.PuestoDestino);
        }
        return new CatalogoAreasPuestosDto
        {
            Areas = areas.OrderBy(a => a.Key).Select(a => new AreaConPuestosDto
            {
                Nombre = a.Key,
                Puestos = a.Value.OrderBy(p => p).ToList()
            }).ToList(),
            TodosLosPuestos = puestos.OrderBy(p => p).ToList()
        };
    }

    public async Task RegistrarSiNoExisteAsync(string? areaNombre, string? puestoNombre)
    {
        var areaLimpia = string.IsNullOrWhiteSpace(areaNombre) ? null : areaNombre.Trim();
        var puestoLimpio = string.IsNullOrWhiteSpace(puestoNombre) ? null : puestoNombre.Trim();
        if (areaLimpia == null && puestoLimpio == null) return;

        AreaTrabajoCatalogo? area = null;
        if (areaLimpia != null)
        {
            area = await _db.AreasTrabajo.FirstOrDefaultAsync(a => a.Nombre == areaLimpia);
            if (area == null)
            {
                area = new AreaTrabajoCatalogo { Nombre = areaLimpia, Activo = true };
                _db.AreasTrabajo.Add(area);
                await _db.SaveChangesAsync();
            }
            else if (!area.Activo)
            {
                area.Activo = true;
                await _db.SaveChangesAsync();
            }
        }

        PuestoTrabajoCatalogo? puesto = null;
        if (puestoLimpio != null)
        {
            puesto = await _db.PuestosTrabajo.FirstOrDefaultAsync(p => p.Nombre == puestoLimpio);
            if (puesto == null)
            {
                puesto = new PuestoTrabajoCatalogo { Nombre = puestoLimpio, Activo = true };
                _db.PuestosTrabajo.Add(puesto);
                await _db.SaveChangesAsync();
            }
            else if (!puesto.Activo)
            {
                puesto.Activo = true;
                await _db.SaveChangesAsync();
            }
        }

        if (area != null && puesto != null)
        {
            var existeRelacion = await _db.AreasPuestosTrabajo
                .AnyAsync(ap => ap.AreaId == area.Id && ap.PuestoId == puesto.Id);
            if (!existeRelacion)
            {
                _db.AreasPuestosTrabajo.Add(new AreaPuestoCatalogo
                {
                    AreaId = area.Id,
                    PuestoId = puesto.Id
                });
                await _db.SaveChangesAsync();
            }
        }
    }
}
