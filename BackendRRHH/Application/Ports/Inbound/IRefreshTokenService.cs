using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Inbound;

public record EmisionRefreshResult(string RawToken, RefreshToken Entity);

public record RotacionRefreshResult(
    bool Exitoso,
    bool ReusoDetectado,
    string Mensaje,
    Guid UserId,
    string UserType,
    string? NuevoRawToken,
    RefreshToken? NuevaEntity);

public interface IRefreshTokenService
{
    Task<EmisionRefreshResult> EmitirAsync(Guid userId, string userType, string? ip, string? userAgent, int diasVigencia = 14);
    Task<RotacionRefreshResult> RotarAsync(string rawToken, string? ip, string? userAgent, int diasVigencia = 14);
    Task<bool> RevocarPorTokenAsync(string rawToken);
    Task RevocarTodosAsync(Guid userId, string userType, string? rawTokenExcluido = null);
    Task<List<RefreshToken>> ObtenerSesionesActivasAsync(Guid userId, string userType);
    Task<bool> RevocarSesionPorIdAsync(Guid sesionId, Guid userId, string userType);
}
