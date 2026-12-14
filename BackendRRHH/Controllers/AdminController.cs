using System.Security.Claims;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Administrador")]
public class AdminController : ControllerBase
{
    private readonly IAdminUseCase _adminUseCase;
    private readonly IRRHHUseCase _rrhhUseCase;

    public AdminController(IAdminUseCase adminUseCase, IRRHHUseCase rrhhUseCase)
    {
        _adminUseCase = adminUseCase;
        _rrhhUseCase = rrhhUseCase;
    }

    private string RolSolicitante => User.IsInRole("SuperAdmin") ? "SuperAdmin" : "Administrador";
    private Guid? SolicitanteId =>
        Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value, out var uid) ? uid : null;

    [HttpGet("usuarios")]
    public async Task<ActionResult<List<UsuarioInternoDto>>> ObtenerUsuarios() =>
        Ok(await _adminUseCase.ObtenerUsuariosInternosAsync());

    [HttpPost("usuarios")]
    public async Task<IActionResult> CrearUsuario([FromBody] CrearUsuarioInternoRequest request)
    {
        try
        {
            var (usuario, claveGenerada, correoEnviado) = await _adminUseCase.CrearUsuarioInternoAsync(request, RolSolicitante);
            return Ok(new { usuario, claveGenerada, correoEnviado });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPut("usuarios/{id:guid}")]
    public async Task<ActionResult<UsuarioInternoDto>> ActualizarUsuario(Guid id, [FromBody] ActualizarUsuarioInternoRequest request)
    {
        try
        {
            return Ok(await _adminUseCase.ActualizarUsuarioInternoAsync(id, request, RolSolicitante, SolicitanteId));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpDelete("usuarios/{id:guid}")]
    public async Task<IActionResult> EliminarUsuario(Guid id)
    {
        try
        {
            await _adminUseCase.EliminarUsuarioInternoAsync(id, SolicitanteId, RolSolicitante);
            return Ok(new { eliminado = true });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("usuarios/{id:guid}/restablecer")]
    public async Task<IActionResult> RestablecerUsuario(Guid id, [FromQuery] bool enviarCorreo = true)
    {
        try
        {
            var (nuevaPassword, correoEnviado) = await _adminUseCase.RestablecerUsuarioInternoAsync(id, enviarCorreo, RolSolicitante);
            return Ok(new { restablecido = true, nuevaPassword, correoEnviado });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("postulantes")]
    public async Task<ActionResult<List<PostulanteResumenDto>>> ObtenerPostulantes() =>
        Ok(await _rrhhUseCase.ObtenerPostulantesAsync());

    [HttpPost("postulantes")]
    public async Task<ActionResult<PostulanteResumenDto>> CrearPostulante([FromBody] CrearPostulanteRequest request)
    {
        try
        {
            request.Encargado = User.FindFirst("nombre")?.Value ?? User.Identity?.Name ?? "Administrador";
            var creado = await _rrhhUseCase.CrearPostulanteYAsignarAsync(request);
            return Ok(creado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPut("postulantes/{id:guid}")]
    public async Task<ActionResult<PostulanteResumenDto>> ActualizarPostulante(Guid id, [FromBody] ActualizarPostulanteAdminRequest request)
    {
        try
        {
            return Ok(await _adminUseCase.ActualizarPostulanteAsync(id, request));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpDelete("postulantes/{id:guid}")]
    public async Task<IActionResult> EliminarPostulante(Guid id)
    {
        try
        {
            await _adminUseCase.EliminarPostulanteAsync(id);
            return Ok(new { eliminado = true });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("postulantes/{id:guid}/reenviar-acceso")]
    public async Task<IActionResult> ReenviarAccesoPostulante(Guid id)
    {
        try
        {
            var enviado = await _rrhhUseCase.ReenviarAccesoAsync(id);
            return Ok(new { enviado, mensaje = enviado ? "Correo enviado al postulante." : "No se pudo enviar el correo." });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("postulantes/{id:guid}/restablecer-acceso")]
    public async Task<IActionResult> RestablecerAccesoPostulante(Guid id)
    {
        try
        {
            var nuevaPassword = await _rrhhUseCase.RestablecerAccesoAsync(id);
            return Ok(new { restablecido = true, nuevaPassword, mensaje = "Acceso de postulante restablecido por 24 horas." });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}
