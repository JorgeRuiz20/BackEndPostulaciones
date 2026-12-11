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

    public async Task<CatalogoAreasPuestosDto> ObtenerCatalogoAsync()
    {
        var areas = await _db.AreasTrabajo
            .AsNoTracking()
            .Where(a => a.Activo)
            .OrderBy(a => a.Nombre)
            .Select(a => new AreaConPuestosDto
            {
                Nombre = a.Nombre,
                Puestos = a.AreasPuestos
                    .Where(ap => ap.Puesto.Activo)
                    .Select(ap => ap.Puesto.Nombre)
                    .OrderBy(n => n)
                    .ToList()
            })
            .ToListAsync();

        var todosLosPuestos = await _db.PuestosTrabajo
            .AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => p.Nombre)
            .ToListAsync();

        return new CatalogoAreasPuestosDto
        {
            Areas = areas,
            TodosLosPuestos = todosLosPuestos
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
