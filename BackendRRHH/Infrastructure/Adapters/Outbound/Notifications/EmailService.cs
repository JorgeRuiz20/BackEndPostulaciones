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
        string claveHtml = string.IsNullOrEmpty(password)
            ? "<p style='margin: 5px 0;'><em>Ingresa con la contraseña temporal enviada previamente. Si no la recuerdas, solicita a Recursos Humanos restablecer tu acceso.</em></p>"
            : $"<p style='margin: 5px 0;'><strong>Contraseña temporal:</strong> {WebUtility.HtmlEncode(password)}</p>";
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
                        * Importante: Ingresa al portal con tu DNI y contraseña temporal. Tus credenciales tienen una vigencia de 24 horas y puedes volver a ingresar durante ese plazo.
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

    public async Task<bool> EnviarAccesoUsuarioInternoAsync(string emailDestino, string nombreUsuario, string username, string password, string rol, string enlacePortal)
    {
        bool esSuper = string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase);
        bool esAdmin = esSuper || string.Equals(rol, "Administrador", StringComparison.OrdinalIgnoreCase);
        string tituloRol = esSuper ? "Super Administrador" : (esAdmin ? "Administrador del Portal" : "Recursos Humanos");
        string colorAcento = esAdmin ? "#1e3a8a" : "#f05a22";
        string descripcionRol = esAdmin
            ? "Has sido designado(a) con el rol de <strong>Administrador</strong> para gestionar usuarios internos, roles, postulantes, credenciales y accesos en el portal de <strong>HIALPESA</strong>."
            : "Se ha habilitado tu acceso con el rol de <strong>Recursos Humanos</strong> para registrar postulantes, asignar evaluaciones psicolaborales y descargar reportes en el portal de <strong>HIALPESA</strong>.";

        string claveHtml = string.IsNullOrEmpty(password)
            ? "<p style='margin: 5px 0;'><em>Tu contraseña actual se mantiene sin cambios.</em></p>"
            : $"<p style='margin: 5px 0;'><strong>Contraseña temporal:</strong> {WebUtility.HtmlEncode(password)}</p>";

        string cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px; overflow: hidden;'>
                <div style='background-color: #262d3d; color: #ffffff; padding: 20px; text-align: center;'>
                    <h2 style='margin: 0; letter-spacing: 1.5px;'>HIALPESA | PORTAL DE EVALUACIONES</h2>
                    <p style='margin: 6px 0 0; font-size: 13px; color: #cbd5e1;'>Credenciales de acceso — {WebUtility.HtmlEncode(tituloRol)}</p>
                </div>
                <div style='padding: 25px; color: #1e293b;'>
                    <p>Hola <strong>{WebUtility.HtmlEncode(nombreUsuario)}</strong>,</p>
                    <p>{descripcionRol}</p>
                    <div style='background-color: #f8fafc; border: 1px solid #cbd5e1; border-radius: 8px; padding: 15px; margin: 20px 0;'>
                        <p style='margin: 5px 0;'><strong>Rol asignado:</strong> {WebUtility.HtmlEncode(tituloRol)}</p>
                        <p style='margin: 5px 0;'><strong>Usuario:</strong> {WebUtility.HtmlEncode(username)}</p>
                        {claveHtml}
                    </div>
                    <p style='text-align: center; margin: 25px 0;'>
                        <a href='{WebUtility.HtmlEncode(enlacePortal)}' style='background-color: {colorAcento}; color: #ffffff; padding: 12px 24px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>
                            INGRESAR AL PORTAL
                        </a>
                    </p>
                    <p style='font-size: 12px; color: #64748b;'>
                        * Por seguridad, te recomendamos resguardar tus credenciales de acceso interno.
                    </p>
                </div>
            </div>";

        try
        {
            await EnviarAsync(emailDestino, nombreUsuario, $"HIALPESA - Credenciales de acceso ({tituloRol})", cuerpoHtml);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el correo de credenciales internas por Brevo.");
            return false;
        }
    }

    public async Task<bool> EnviarRechazoSolicitudAsync(string emailDestino, string nombrePostulante, string puesto, string areaTrabajo, string motivoRechazo, int rechazosConsecutivos, DateTime? bloqueoHasta)
    {
        string avisoBloqueo = bloqueoHasta.HasValue
            ? $@"<div style='background-color: #fff7ed; border: 1px solid #fdba74; border-radius: 8px; padding: 14px; margin: 18px 0; color: #9a3412;'>
                    <strong>Aviso importante:</strong> Al registrar {rechazosConsecutivos} solicitudes rechazadas consecutivas, tu DNI contará con una pausa temporal para nuevas postulaciones hasta el <strong>{bloqueoHasta.Value.AddHours(-5):dd/MM/yyyy HH:mm}</strong> (hora Perú). Si consideras que se trata de un error, comunícate con Recursos Humanos.
                 </div>"
            : string.Empty;

        string cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px; overflow: hidden;'>
                <div style='background-color: #F58426; color: #ffffff; padding: 20px; text-align: center;'>
                    <h2 style='margin: 0; letter-spacing: 1.5px;'>HIALPESA | PORTAL DE RECLUTAMIENTO</h2>
                </div>
                <div style='padding: 25px; color: #1e293b;'>
                    <p>Estimado(a) <strong>{WebUtility.HtmlEncode(nombrePostulante)}</strong>,</p>
                    <p>Agradecemos tu interés en formar parte de <strong>HIALPESA</strong> para el puesto de <strong>{WebUtility.HtmlEncode(puesto)}</strong> ({WebUtility.HtmlEncode(areaTrabajo)}).</p>
                    <p>En esta oportunidad, el equipo de Recursos Humanos no ha aprobado tu solicitud de evaluación por el siguiente motivo:</p>
                    <div style='background-color: #f8fafc; border-left: 4px solid #F58426; border-radius: 6px; padding: 14px 16px; margin: 18px 0;'>
                        {WebUtility.HtmlEncode(motivoRechazo)}
                    </div>
                    {avisoBloqueo}
                    <p style='font-size: 13px; color: #64748b;'>
                        Te agradecemos nuevamente por tu tiempo y te deseamos éxitos en tus próximos proyectos profesionales.
                    </p>
                </div>
            </div>";

        try
        {
            await EnviarAsync(emailDestino, nombrePostulante, "HIALPESA - Actualización sobre tu solicitud de postulación", cuerpoHtml);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el correo de rechazo de solicitud por Brevo.");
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
