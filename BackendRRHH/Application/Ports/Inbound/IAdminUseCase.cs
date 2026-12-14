using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface IAdminUseCase
{
    Task<List<UsuarioInternoDto>> ObtenerUsuariosInternosAsync();
    Task<(UsuarioInternoDto Usuario, string ClaveGenerada, bool CorreoEnviado)> CrearUsuarioInternoAsync(CrearUsuarioInternoRequest request);
    Task<UsuarioInternoDto> ActualizarUsuarioInternoAsync(Guid id, ActualizarUsuarioInternoRequest request);
    Task EliminarUsuarioInternoAsync(Guid id, Guid? solicitanteId);
    Task<(string NuevaPassword, bool CorreoEnviado)> RestablecerUsuarioInternoAsync(Guid id, bool enviarCorreo = true);

    Task<PostulanteResumenDto> ActualizarPostulanteAsync(Guid id, ActualizarPostulanteAdminRequest request);
    Task EliminarPostulanteAsync(Guid id);
}
