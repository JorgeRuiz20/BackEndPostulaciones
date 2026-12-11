using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Outbound;

public interface ICatalogoAreasPuestosRepository
{
    Task<CatalogoAreasPuestosDto> ObtenerCatalogoAsync();
    Task RegistrarSiNoExisteAsync(string? areaNombre, string? puestoNombre);
}
