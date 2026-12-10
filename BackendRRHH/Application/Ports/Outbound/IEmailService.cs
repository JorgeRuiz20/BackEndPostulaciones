namespace BackendRRHH.Application.Ports.Outbound;

public interface IEmailService
{
    Task<bool> EnviarAccesoPostulanteAsync(string emailDestino, string nombrePostulante, string dni, string password, string enlaceAcceso);
}
