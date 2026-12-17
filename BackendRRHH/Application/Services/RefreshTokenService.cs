using System.Security.Cryptography;
using System.Text;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _repo;

    public RefreshTokenService(IRefreshTokenRepository repo)
    {
        _repo = repo;
    }

    public async Task<EmisionRefreshResult> EmitirAsync(Guid userId, string userType, string? ip, string? userAgent, int diasVigencia = 14)
    {
        var raw = GenerarTokenSeguro();
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            UserType = userType,
            TokenHash = HashSha256(raw),
            FamilyId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(diasVigencia),
            CreatedByIp = Limitar(ip, 64),
            UserAgent = Limitar(userAgent, 512)
        };
        await _repo.CrearAsync(entity);
        return new EmisionRefreshResult(raw, entity);
    }

    public async Task<RotacionRefreshResult> RotarAsync(string rawToken, string? ip, string? userAgent, int diasVigencia = 14)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return new RotacionRefreshResult(false, false, "Refresh token no proporcionado.", Guid.Empty, string.Empty, null, null);

        var hash = HashSha256(rawToken.Trim());
        var actual = await _repo.ObtenerPorHashAsync(hash);
        if (actual == null)
            return new RotacionRefreshResult(false, false, "Refresh token inválido.", Guid.Empty, string.Empty, null, null);

        var ahora = DateTime.UtcNow;

        // Detección de reuso: si alguien intenta usar un token ya rotado/revocado, revocar familia y sesiones del usuario.
        if (actual.RevokedAt != null)
        {
            await _repo.RevocarFamiliaAsync(actual.FamilyId, ahora);
            await _repo.RevocarTodosPorUsuarioAsync(actual.UserId, actual.UserType, ahora);
            return new RotacionRefreshResult(false, true, "Se detectó reutilización de sesión. Todas las sesiones han sido revocadas por seguridad.", actual.UserId, actual.UserType, null, null);
        }

        if (ahora >= actual.ExpiresAt)
        {
            actual.RevokedAt = ahora;
            await _repo.ActualizarAsync(actual);
            return new RotacionRefreshResult(false, false, "La sesión expiró. Inicia sesión nuevamente.", actual.UserId, actual.UserType, null, null);
        }

        var nuevoRaw = GenerarTokenSeguro();
        var nuevo = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = actual.UserId,
            UserType = actual.UserType,
            TokenHash = HashSha256(nuevoRaw),
            FamilyId = actual.FamilyId,
            CreatedAt = ahora,
            ExpiresAt = ahora.AddDays(diasVigencia),
            CreatedByIp = Limitar(ip, 64),
            UserAgent = Limitar(userAgent, 512)
        };

        actual.RevokedAt = ahora;
        actual.ReplacedByTokenId = nuevo.Id;

        await _repo.CrearAsync(nuevo);
        await _repo.ActualizarAsync(actual);

        return new RotacionRefreshResult(true, false, "Sesión renovada.", actual.UserId, actual.UserType, nuevoRaw, nuevo);
    }

    public async Task<bool> RevocarPorTokenAsync(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return false;
        var actual = await _repo.ObtenerPorHashAsync(HashSha256(rawToken.Trim()));
        if (actual == null || actual.RevokedAt != null) return false;
        actual.RevokedAt = DateTime.UtcNow;
        await _repo.ActualizarAsync(actual);
        return true;
    }

    public Task RevocarTodosAsync(Guid userId, string userType, string? rawTokenExcluido = null)
    {
        var hashExcluido = string.IsNullOrWhiteSpace(rawTokenExcluido) ? null : HashSha256(rawTokenExcluido.Trim());
        return _repo.RevocarTodosPorUsuarioAsync(userId, userType, DateTime.UtcNow, hashExcluido);
    }

    public Task<List<RefreshToken>> ObtenerSesionesActivasAsync(Guid userId, string userType) =>
        _repo.ObtenerActivosPorUsuarioAsync(userId, userType);

    public async Task<bool> RevocarSesionPorIdAsync(Guid sesionId, Guid userId, string userType)
    {
        var token = await _repo.ObtenerPorIdAsync(sesionId);
        if (token == null || token.UserId != userId || !string.Equals(token.UserType, userType, StringComparison.Ordinal))
            return false;
        if (token.RevokedAt == null)
        {
            token.RevokedAt = DateTime.UtcNow;
            await _repo.ActualizarAsync(token);
        }
        return true;
    }

    private static string GenerarTokenSeguro()
    {
        var bytes = RandomNumberGenerator.GetBytes(32); // 256 bits
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    public static string HashSha256(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    private static string? Limitar(string? valor, int max) =>
        string.IsNullOrWhiteSpace(valor) ? null : (valor.Length <= max ? valor : valor[..max]);
}
