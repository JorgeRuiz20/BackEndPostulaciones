using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Outbound;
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
}
