using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthUseCase _authUseCase;

    public AuthController(IAuthUseCase authUseCase)
    {
        _authUseCase = authUseCase;
    }

    [HttpPost("login")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginUnificado([FromBody] LoginUnificadoRequest request)
    {
        var response = await _authUseCase.LoginUnificadoAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        return Ok(response);
    }

    [HttpPost("login-postulante")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginPostulante([FromBody] LoginPostulanteRequest request)
    {
        var response = await _authUseCase.LoginPostulanteAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        return Ok(response);
    }

    [HttpPost("login-rrhh")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> LoginRRHH([FromBody] LoginRRHHRequest request)
    {
        var response = await _authUseCase.LoginRRHHAsync(request);
        if (!response.Exitoso)
            return Unauthorized(response);

        return Ok(response);
    }

    [HttpGet("validar-token/{token}")]
    [EnableRateLimiting("inicio-sesion")]
    public async Task<ActionResult<AuthResponse>> ValidarToken(string token)
    {
        var response = await _authUseCase.ValidarTokenAccesoAsync(token);
        if (!response.Exitoso)
            return NotFound(response);

        return Ok(response);
    }

    [HttpPost("cerrar-sesion")]
    [Authorize(Roles = "Postulante")]
    public async Task<IActionResult> CerrarSesion([FromBody] CerrarSesionRequest request)
    {
        var postulanteIdStr = User.FindFirst("postulanteId")?.Value;
        if (!Guid.TryParse(postulanteIdStr, out _)) return Unauthorized();
        if (Guid.TryParse(postulanteIdStr, out var postulanteId))
        {
            if (!await _authUseCase.CerrarSesionPostulanteAsync(postulanteId, request.EvaluacionId, request.RespuestasJson))
                return BadRequest(new { mensaje = "No se pudo guardar el avance o la prueba ya venció." });
        }
        return Ok(new { bloqueado = true, mensaje = "Sesión cerrada y acceso de un solo uso finalizado." });
    }
}

public class CerrarSesionRequest
{
    public Guid? EvaluacionId { get; set; }
    public string? RespuestasJson { get; set; }
}
