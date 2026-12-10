using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface IUsuarioRRHHRepository
{
    Task<UsuarioRRHH?> ObtenerPorUsernameAsync(string username);
}
