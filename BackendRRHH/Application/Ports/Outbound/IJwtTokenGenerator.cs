namespace BackendRRHH.Application.Ports.Outbound;

public interface IJwtTokenGenerator
{
    string GenerarTokenPostulante(Guid postulanteId, string dni, string nombreCompleto, string tokenAcceso);
    string GenerarTokenRRHH(Guid usuarioId, string username, string nombreCompleto, string rol);
}
