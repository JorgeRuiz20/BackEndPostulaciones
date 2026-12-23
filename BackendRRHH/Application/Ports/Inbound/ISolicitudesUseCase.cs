using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface ISolicitudesUseCase
{
    Task<ValidacionDniResponse> ValidarDniAsync(string dni);
    Task<SolicitudPostulacionDto> CrearSolicitudPublicaAsync(CrearSolicitudPublicaRequest request);
    Task<List<SolicitudPostulacionDto>> ListarSolicitudesAsync(string? estado = null);
    Task<int> ContarPendientesAsync();
    Task<AccionSolicitudResponse> AprobarSolicitudAsync(Guid id, AprobarSolicitudRequest request, Guid? usuarioId, string? usuarioNombre);
    Task<AccionSolicitudResponse> RechazarSolicitudAsync(Guid id, RechazarSolicitudRequest request, Guid? usuarioId, string? usuarioNombre);
}
