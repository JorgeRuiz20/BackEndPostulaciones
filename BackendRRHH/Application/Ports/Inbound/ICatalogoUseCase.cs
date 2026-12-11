using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface ICatalogoUseCase
{
    Task<List<PruebaCatalogoDto>> ObtenerPruebasAsync();
    Task<PruebaCatalogoDto?> ObtenerPruebaPorCodigoAsync(string codigo);
    Task<CatalogoAreasPuestosDto> ObtenerAreasYPuestosAsync();
}
