using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface IRefreshTokenRepository
{
    Task CrearAsync(RefreshToken token);
    Task<RefreshToken?> ObtenerPorHashAsync(string tokenHash);
    Task<RefreshToken?> ObtenerPorIdAsync(Guid id);
    Task<List<RefreshToken>> ObtenerActivosPorUsuarioAsync(Guid userId, string userType);
    Task ActualizarAsync(RefreshToken token);
    Task RevocarFamiliaAsync(Guid familyId, DateTime revocadoEn);
    Task RevocarTodosPorUsuarioAsync(Guid userId, string userType, DateTime revocadoEn, string? hashExcluido = null);
}
