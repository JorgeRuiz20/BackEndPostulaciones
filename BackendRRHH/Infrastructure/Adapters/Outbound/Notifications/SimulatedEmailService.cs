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
}
