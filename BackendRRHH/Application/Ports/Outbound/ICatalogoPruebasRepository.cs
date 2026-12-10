using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface ICatalogoPruebasRepository
{
    Task<List<PruebaCatalogo>> ObtenerTodasAsync();
    Task<PruebaCatalogo?> ObtenerPorCodigoAsync(string codigo);
}
