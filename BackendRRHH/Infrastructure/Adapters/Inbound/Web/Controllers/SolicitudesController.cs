using System.Security.Claims;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendRRHH.Infrastructure.Adapters.Inbound.Web.Controllers;

[ApiController]
[Authorize(Roles = "RecursosHumanos,Administrador,SuperAdmin")]
[Route("api/solicitudes")]
public class SolicitudesController : ControllerBase
{
    private readonly ISolicitudesUseCase _solicitudes;

    public SolicitudesController(ISolicitudesUseCase solicitudes)
    {
        _solicitudes = solicitudes;
    }

    [HttpGet]
    public async Task<ActionResult<List<SolicitudPostulacionDto>>> Listar([FromQuery] string? estado = null)
    {
        var items = await _solicitudes.ListarSolicitudesAsync(estado);
        return Ok(items);
    }

    [HttpGet("pendientes/conteo")]
    public async Task<ActionResult<object>> ContarPendientes()
    {
        var total = await _solicitudes.ContarPendientesAsync();
        return Ok(new { pendientes = total });
    }

    [HttpPost("{id:guid}/aprobar")]
    public async Task<ActionResult<AccionSolicitudResponse>> Aprobar(Guid id, [FromBody] AprobarSolicitudRequest request)
    {
        var (uid, nombre) = ObtenerUsuarioActual();
        var res = await _solicitudes.AprobarSolicitudAsync(id, request, uid, nombre);
        return Ok(res);
    }

    [HttpPost("{id:guid}/rechazar")]
    public async Task<ActionResult<AccionSolicitudResponse>> Rechazar(Guid id, [FromBody] RechazarSolicitudRequest request)
    {
        var (uid, nombre) = ObtenerUsuarioActual();
        var res = await _solicitudes.RechazarSolicitudAsync(id, request, uid, nombre);
        return Ok(res);
    }

    private (Guid? id, string? nombre) ObtenerUsuarioActual()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        Guid? uid = Guid.TryParse(sub, out var parsed) ? parsed : null;
        var nombre = User.FindFirstValue("nombreCompleto")
            ?? User.FindFirstValue(ClaimTypes.Name)
            ?? User.Identity?.Name;
        return (uid, nombre);
    }
}
