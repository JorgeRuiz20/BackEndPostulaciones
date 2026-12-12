using System.Net;
using System.Net.Http.Json;
using BackendRRHH.Application.Ports.Outbound;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Notifications;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly HttpClient _http;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger, HttpClient http)
    {
        _config = config;
        _http = http;
        _logger = logger;
    }

    public async Task<bool> EnviarAccesoPostulanteAsync(string emailDestino, string nombrePostulante, string dni, string password, string enlaceAcceso)
    {
        string claveHtml = string.IsNullOrEmpty(password) ? "<p>Usa el enlace de acceso para ingresar.</p>" : $"<p><strong>Contraseña temporal:</strong> {WebUtility.HtmlEncode(password)}</p>";
        string cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px; overflow: hidden;'>
                <div style='background-color: #262d3d; color: #ffffff; padding: 20px; text-align: center;'>
                    <h2 style='margin: 0; letter-spacing: 2px;'>HIALPESA | PORTAL DE EVALUACIONES</h2>
                </div>
                <div style='padding: 25px; color: #1e293b;'>
                    <p>Estimado(a) <strong>{WebUtility.HtmlEncode(nombrePostulante)}</strong>,</p>
                    <p>Has sido seleccionado(a) para continuar con el proceso de selección en <strong>HIALPESA</strong>. Por favor, ingresa al portal digital para completar tus evaluaciones asignadas.</p>
                    <div style='background-color: #f8fafc; border: 1px solid #cbd5e1; border-radius: 8px; padding: 15px; margin: 20px 0;'>
                        <p style='margin: 5px 0;'><strong>Usuario (DNI):</strong> {WebUtility.HtmlEncode(dni)}</p>
                        {claveHtml}
                    </div>
                    <p style='text-align: center; margin: 25px 0;'>
                        <a href='{WebUtility.HtmlEncode(enlaceAcceso)}' style='background-color: #f05a22; color: #ffffff; padding: 12px 24px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>
                            INGRESAR AL PORTAL DE EVALUACIONES
                        </a>
                    </p>
                    <p style='font-size: 12px; color: #64748b;'>
                        * Importante: Tu enlace y credenciales tienen una vigencia de 24 horas desde el envío y son de un solo uso. Al finalizar tus evaluaciones o cerrar sesión, tus credenciales quedarán bloqueadas por seguridad.
                    </p>
                </div>
            </div>";

        try
        {
            await EnviarAsync(emailDestino, nombrePostulante, "HIALPESA - Acceso a Evaluaciones de Ingreso", cuerpoHtml);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el correo por Brevo.");
            return false;
        }
    }

    public async Task<string> EnviarAsync(string destinatario, string nombre, string asunto, string html)
    {
        var key = _config["BREVO_APIKEY"] ?? throw new InvalidOperationException("BREVO_APIKEY no configurado.");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", key);
        request.Content = JsonContent.Create(new {
            sender = new { name = "hialpesa", email = "yopesoy300@gmail.com" },
            to = new[] { new { email = destinatario, name = nombre } },
            subject = asunto,
            htmlContent = html
        });
        using var response = await _http.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Brevo HTTP {(int)response.StatusCode}: {body}");
        return body;
    }

    public Task<string> EnviarCredenciales(string destinatarioEmail, string destinatarioNombre, string usuario, string password) =>
        EnviarAsync(destinatarioEmail, destinatarioNombre, "HIALPESA - Credenciales", $"<p>Usuario: {WebUtility.HtmlEncode(usuario)}</p><p>Contraseña temporal: {WebUtility.HtmlEncode(password)}</p>");
}
