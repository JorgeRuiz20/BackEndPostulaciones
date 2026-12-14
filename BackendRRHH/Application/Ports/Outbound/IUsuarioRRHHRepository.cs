using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface IUsuarioRRHHRepository
{
    Task<UsuarioRRHH?> ObtenerPorUsernameAsync(string username);
    Task<UsuarioRRHH?> ObtenerPorIdAsync(Guid id);
    Task<List<UsuarioRRHH>> ObtenerTodosAsync();
    Task<UsuarioRRHH> CrearAsync(UsuarioRRHH usuario);
    Task ActualizarAsync(UsuarioRRHH usuario);
    Task EliminarAsync(Guid id);
}
