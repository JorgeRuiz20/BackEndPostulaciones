using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface IAuthUseCase
{
    Task<AuthResponse> LoginPostulanteAsync(LoginPostulanteRequest request);
    Task<AuthResponse> LoginRRHHAsync(LoginRRHHRequest request);
    Task<AuthResponse> LoginUnificadoAsync(LoginUnificadoRequest request);
    Task<AuthResponse> ValidarTokenAccesoAsync(string token);
    Task<AuthResponse?> GenerarRespuestaDesdeRefreshAsync(Guid userId, string userType);
    Task<bool> CerrarSesionPostulanteAsync(Guid postulanteId, Guid? evaluacionId, string? respuestas);
}
