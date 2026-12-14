using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface IAdminUseCase
{
    Task<List<UsuarioInternoDto>> ObtenerUsuariosInternosAsync();
    Task<(UsuarioInternoDto Usuario, string ClaveGenerada, bool CorreoEnviado)> CrearUsuarioInternoAsync(CrearUsuarioInternoRequest request, string rolSolicitante);
    Task<UsuarioInternoDto> ActualizarUsuarioInternoAsync(Guid id, ActualizarUsuarioInternoRequest request, string rolSolicitante, Guid? solicitanteId);
    Task EliminarUsuarioInternoAsync(Guid id, Guid? solicitanteId, string rolSolicitante);
    Task<(string NuevaPassword, bool CorreoEnviado)> RestablecerUsuarioInternoAsync(Guid id, bool enviarCorreo, string rolSolicitante);

    Task<PostulanteResumenDto> ActualizarPostulanteAsync(Guid id, ActualizarPostulanteAdminRequest request);
    Task EliminarPostulanteAsync(Guid id);
}
