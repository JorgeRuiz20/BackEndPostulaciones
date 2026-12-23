using BackendRRHH.Application.Ports.Outbound;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Notifications;

public class SimulatedEmailService : IEmailService
{
    private readonly ILogger<SimulatedEmailService> _logger;

    public SimulatedEmailService(ILogger<SimulatedEmailService> logger)
    {
        _logger = logger;
    }

    public Task<bool> EnviarAccesoPostulanteAsync(string emailDestino, string nombrePostulante, string dni, string password, string enlaceAcceso)
    {
        _logger.LogInformation("Envío simulado: no se ha enviado ningún correo real.");
        return Task.FromResult(false);
    }

    public Task<bool> EnviarAccesoUsuarioInternoAsync(string emailDestino, string nombreUsuario, string username, string password, string rol, string enlacePortal)
    {
        _logger.LogInformation("Envío simulado de usuario interno: no se ha enviado ningún correo real.");
        return Task.FromResult(false);
    }

    public Task<bool> EnviarRechazoSolicitudAsync(string emailDestino, string nombrePostulante, string puesto, string areaTrabajo, string motivoRechazo, int rechazosConsecutivos, DateTime? bloqueoHasta)
    {
        _logger.LogInformation("Envío simulado de rechazo de solicitud: no se ha enviado ningún correo real.");
        return Task.FromResult(false);
    }
}
