using System.Security.Claims;
using System.Security.Cryptography;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthUseCase _authUseCase;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IConfiguration _config;

    public AuthController(
        IAuthUseCase authUseCase,
        IRefreshTokenService refreshTokenService,
        IConfiguration config)
    {
        _authUseCase = authUseCase;
        _refreshTokenService = refreshTokenService;
        _config = config;
    }

    [HttpPost("login")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginUnificado([FromBody] LoginUnificadoRequest request)
    {
        var response = await _authUseCase.LoginUnificadoAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        await EmitirCookiesSesionAsync(response);
        return Ok(response);
    }

    [HttpPost("login-postulante")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginPostulante([FromBody] LoginPostulanteRequest request)
    {
        var response = await _authUseCase.LoginPostulanteAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        await EmitirCookiesSesionAsync(response);
        return Ok(response);
    }

    [HttpPost("login-rrhh")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginRRHH([FromBody] LoginRRHHRequest request)
    {
        var response = await _authUseCase.LoginRRHHAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        await EmitirCookiesSesionAsync(response);
        return Ok(response);
    }

    [HttpGet("validar-token/{token}")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> ValidarToken(string token)
    {
        var response = await _authUseCase.ValidarTokenAccesoAsync(token);
        if (!response.Exitoso)
            return NotFound(response);

        await EmitirCookiesSesionAsync(response);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<IActionResult> Refresh()
    {
        var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
        if (!Request.Cookies.TryGetValue(refreshCookieName, out var rawToken) || string.IsNullOrWhiteSpace(rawToken))
        {
            return Unauthorized(new { motivo = "SIN_COOKIE", mensaje = "No se encontró cookie de sesión." });
        }

        if (!ValidarCsrfDoubleSubmit())
        {
            return Forbid();
        }

        var dias = int.TryParse(_config["AuthCookies:RefreshDays"], out var d) ? d : 14;
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var rotacion = await _refreshTokenService.RotarAsync(rawToken, ip, userAgent, dias);
        if (!rotacion.Exitoso || string.IsNullOrEmpty(rotacion.NuevoRawToken))
        {
            LimpiarCookiesSesion();
            return Unauthorized(new
            {
                motivo = rotacion.ReusoDetectado ? "REUSO_DETECTADO" : "TOKEN_INVALIDO",
                mensaje = rotacion.Mensaje
            });
        }

        var respuesta = await _authUseCase.GenerarRespuestaDesdeRefreshAsync(rotacion.UserId, rotacion.UserType);
        if (respuesta == null || !respuesta.Exitoso)
        {
            await _refreshTokenService.RevocarPorTokenAsync(rotacion.NuevoRawToken);
            LimpiarCookiesSesion();
            return Unauthorized(new { motivo = "USUARIO_INACTIVO", mensaje = "La cuenta o acceso ya no se encuentra activo." });
        }

        var csrf = EstablecerCookies(rotacion.NuevoRawToken, dias);
        respuesta.CsrfToken = csrf;
        return Ok(respuesta);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
        if (Request.Cookies.TryGetValue(refreshCookieName, out var rawToken) && !string.IsNullOrWhiteSpace(rawToken))
        {
            if (!ValidarCsrfDoubleSubmit())
                return Forbid();
            await _refreshTokenService.RevocarPorTokenAsync(rawToken);
        }

        LimpiarCookiesSesion();
        return Ok(new { cerrado = true, mensaje = "Sesión cerrada correctamente." });
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll([FromQuery] bool excluirActual = false)
    {
        if (!ValidarCsrfDoubleSubmit())
            return Forbid();

        var (userId, userType) = ObtenerIdentidadActual();
        if (userId == Guid.Empty) return Unauthorized();

        string? rawExcluido = null;
        if (excluirActual)
        {
            var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
            Request.Cookies.TryGetValue(refreshCookieName, out rawExcluido);
        }

        await _refreshTokenService.RevocarTodosAsync(userId, userType, rawExcluido);
        if (!excluirActual)
        {
            LimpiarCookiesSesion();
        }
        return Ok(new
        {
            cerradoTodas = true,
            excluyoActual = excluirActual,
            mensaje = excluirActual
                ? "Todas las demás sesiones han sido cerradas."
                : "Todas las sesiones han sido cerradas."
        });
    }

    [HttpGet("sessions")]
    [Authorize]
    public async Task<ActionResult<List<SesionActivaDto>>> ObtenerSesiones()
    {
        var (userId, userType) = ObtenerIdentidadActual();
        if (userId == Guid.Empty) return Unauthorized();

        var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
        string? hashActual = null;
        if (Request.Cookies.TryGetValue(refreshCookieName, out var rawToken) && !string.IsNullOrWhiteSpace(rawToken))
            hashActual = RefreshTokenService.HashSha256(rawToken.Trim());

        var sesiones = await _refreshTokenService.ObtenerSesionesActivasAsync(userId, userType);
        var dto = sesiones.Select(s => new SesionActivaDto
        {
            Id = s.Id,
            CreatedAt = s.CreatedAt,
            ExpiresAt = s.ExpiresAt,
            CreatedByIp = s.CreatedByIp,
            UserAgent = s.UserAgent,
            EsActual = hashActual != null && string.Equals(s.TokenHash, hashActual, StringComparison.Ordinal)
        }).ToList();

        return Ok(dto);
    }

    [HttpDelete("sessions/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> RevocarSesion(Guid id)
    {
        if (!ValidarCsrfDoubleSubmit())
            return Forbid();

        var (userId, userType) = ObtenerIdentidadActual();
        if (userId == Guid.Empty) return Unauthorized();

        var revocada = await _refreshTokenService.RevocarSesionPorIdAsync(id, userId, userType);
        if (!revocada) return NotFound(new { mensaje = "Sesión no encontrada." });

        return Ok(new { revocada = true });
    }

    [HttpPost("cerrar-sesion")]
    [Authorize(Roles = "Postulante")]
    public async Task<IActionResult> CerrarSesion([FromBody] CerrarSesionRequest request)
    {
        var postulanteIdStr = User.FindFirst("postulanteId")?.Value;
        if (!Guid.TryParse(postulanteIdStr, out var postulanteId)) return Unauthorized();

        if (!await _authUseCase.CerrarSesionPostulanteAsync(postulanteId, request.EvaluacionId, request.RespuestasJson))
            return BadRequest(new { mensaje = "No se pudo guardar el avance o la prueba ya venció." });

        await _refreshTokenService.RevocarTodosAsync(postulanteId, "Postulante");
        LimpiarCookiesSesion();
        return Ok(new { bloqueado = true, mensaje = "Sesión cerrada y acceso de un solo uso finalizado." });
    }

    private (Guid UserId, string UserType) ObtenerIdentidadActual()
    {
        if (User.IsInRole("Postulante"))
        {
            var pid = User.FindFirst("postulanteId")?.Value;
            return Guid.TryParse(pid, out var g) ? (g, "Postulante") : (Guid.Empty, string.Empty);
        }

        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var uid) ? (uid, "RRHH") : (Guid.Empty, string.Empty);
    }

    private async Task EmitirCookiesSesionAsync(AuthResponse response)
    {
        var userType = string.Equals(response.Rol, "Postulante", StringComparison.Ordinal) ? "Postulante" : "RRHH";
        var userId = userType == "Postulante" ? response.PostulanteId : response.UsuarioId;
        if (!userId.HasValue || userId.Value == Guid.Empty) return;

        var dias = int.TryParse(_config["AuthCookies:RefreshDays"], out var d) ? d : 14;
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        var emision = await _refreshTokenService.EmitirAsync(userId.Value, userType, ip, userAgent, dias);
        response.CsrfToken = EstablecerCookies(emision.RawToken, dias);
    }

    /*
     * NOTA DE DESPLIEGUE Y COOKIES CROSS-DOMAIN:
     * En el entorno actual de prueba (github.io -> ngrok-free.dev) SameSite=None + Secure=true
     * funciona porque ambos extremos usan HTTPS. Sin embargo, navegadores con bloqueo estricto
     * de cookies de terceros (Safari ITP o Chrome con bloqueo third-party) pueden impedir que la
     * cookie HttpOnly viaje entre dominios distintos.
     * En producción definitiva, al mover frontend y backend a un dominio raíz compartido
     * (ej. app.hialpesa.com / api.hialpesa.com), basta configurar en appsettings:
     *   AuthCookies:SameSite = "Lax" y AuthCookies:Domain = ".hialpesa.com".
     */
    private string EstablecerCookies(string rawRefreshToken, int dias)
    {
        var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
        var csrfCookieName = _config["AuthCookies:CsrfCookieName"] ?? "XSRF-TOKEN";
        var expira = DateTimeOffset.UtcNow.AddDays(dias);

        Response.Cookies.Append(refreshCookieName, rawRefreshToken, ConstruirCookieOptions(httpOnly: true, path: "/api/auth", expira));

        var csrfToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
        Response.Cookies.Append(csrfCookieName, csrfToken, ConstruirCookieOptions(httpOnly: false, path: "/", expira));
        return csrfToken;
    }

    private void LimpiarCookiesSesion()
    {
        var refreshCookieName = _config["AuthCookies:RefreshCookieName"] ?? "hialpesa_refresh";
        var csrfCookieName = _config["AuthCookies:CsrfCookieName"] ?? "XSRF-TOKEN";
        Response.Cookies.Delete(refreshCookieName, ConstruirCookieOptions(httpOnly: true, path: "/api/auth", null));
        Response.Cookies.Delete(csrfCookieName, ConstruirCookieOptions(httpOnly: false, path: "/", null));
    }

    private CookieOptions ConstruirCookieOptions(bool httpOnly, string path, DateTimeOffset? expires)
    {
        var sameSiteRaw = _config["AuthCookies:SameSite"] ?? "None";
        var sameSite = Enum.TryParse<SameSiteMode>(sameSiteRaw, true, out var parsed)
            ? parsed
            : SameSiteMode.None;
        var secure = bool.TryParse(_config["AuthCookies:Secure"], out var s) ? s : true;
        var domain = _config["AuthCookies:Domain"];

        return new CookieOptions
        {
            HttpOnly = httpOnly,
            Secure = secure,
            SameSite = sameSite,
            Domain = string.IsNullOrWhiteSpace(domain) ? null : domain.Trim(),
            Path = path,
            Expires = expires
        };
    }

    private bool ValidarCsrfDoubleSubmit()
    {
        var requireCsrf = !bool.TryParse(_config["AuthCookies:RequireCsrf"], out var req) || req;
        if (!requireCsrf) return true;

        var csrfCookieName = _config["AuthCookies:CsrfCookieName"] ?? "XSRF-TOKEN";
        var csrfHeaderName = _config["AuthCookies:CsrfHeaderName"] ?? "X-XSRF-TOKEN";

        if (Request.Cookies.TryGetValue(csrfCookieName, out var cookieVal) &&
            !string.IsNullOrWhiteSpace(cookieVal) &&
            Request.Headers.TryGetValue(csrfHeaderName, out var headerVal) &&
            !string.IsNullOrWhiteSpace(headerVal))
        {
            return CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(cookieVal),
                System.Text.Encoding.UTF8.GetBytes(headerVal.ToString()));
        }

        // En despliegue cross-domain (ej. github.io -> ngrok) tras F5, document.cookie del frontend
        // no puede leer XSRF-TOKEN de otro dominio. Permitir /refresh solo si el Origin está en la
        // lista blanca de CORS y trae un header custom CORS-preflighted (X-Requested-With).
        var isRefresh = Request.Path.StartsWithSegments("/api/auth/refresh", StringComparison.OrdinalIgnoreCase);
        if (isRefresh && Request.Headers.TryGetValue("X-Requested-With", out var xrw) && xrw == "XMLHttpRequest")
        {
            var origin = Request.Headers.Origin.ToString();
            var allowed = _config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            if (!string.IsNullOrWhiteSpace(origin) &&
                allowed.Contains(origin, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

public class CerrarSesionRequest
{
    public Guid? EvaluacionId { get; set; }
    public string? RespuestasJson { get; set; }
}
