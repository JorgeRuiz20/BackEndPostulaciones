using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "RecursosHumanos,Administrador,SuperAdmin")]
public class RRHHController : ControllerBase
{
    private readonly IRRHHUseCase _rrhhUseCase;

    public RRHHController(IRRHHUseCase rrhhUseCase)
    {
        _rrhhUseCase = rrhhUseCase;
    }

    [HttpGet("postulantes")]
    public async Task<ActionResult<List<PostulanteResumenDto>>> ObtenerPostulantes([FromQuery] string? busqueda, [FromQuery] string? estado)
    {
        var postulantes = await _rrhhUseCase.ObtenerPostulantesAsync(busqueda, estado);
        return Ok(postulantes);
    }

    [HttpGet("postulantes/{postulanteId:guid}")]
    public async Task<ActionResult<DetallePostulanteDto>> ObtenerDetallePostulante(Guid postulanteId)
    {
        var detalle = await _rrhhUseCase.ObtenerDetallePostulanteAsync(postulanteId);
        if (detalle == null)
            return NotFound(new { mensaje = "Postulante no encontrado." });

        return Ok(detalle);
    }

    [HttpPost("postulantes")]
    public async Task<ActionResult<PostulanteResumenDto>> CrearPostulante([FromBody] CrearPostulanteRequest request)
    {
        try
        {
            request.Encargado = User.FindFirst("nombre")?.Value ?? User.Identity?.Name ?? "Administrador RR. HH.";
            var creado = await _rrhhUseCase.CrearPostulanteYAsignarAsync(request);
            return CreatedAtAction(nameof(ObtenerDetallePostulante), new { postulanteId = creado.Id }, creado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("postulantes/{postulanteId:guid}/pruebas")]
    public async Task<IActionResult> AsignarPruebas(Guid postulanteId, [FromBody] List<AsignacionPruebaConfig> pruebas)
    {
        try { return Ok(new { asignadas = await _rrhhUseCase.AsignarPruebasAdicionalesAsync(postulanteId, pruebas) }); }
        catch (DomainException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }

    [HttpPost("reenviar-acceso/{postulanteId:guid}")]
    public async Task<IActionResult> ReenviarAcceso(Guid postulanteId)
    {
        try
        {
            var enviado = await _rrhhUseCase.ReenviarAccesoAsync(postulanteId);
            return Ok(new { enviado, mensaje = enviado ? "El proveedor aceptó el correo de acceso." : "No se pudo enviar el correo. Revisa la configuración y el estado antes de reintentar." });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("restablecer-acceso/{postulanteId:guid}")]
    public async Task<IActionResult> RestablecerAcceso(Guid postulanteId)
    {
        try
        {
            var nuevaPassword = await _rrhhUseCase.RestablecerAccesoAsync(postulanteId);
            return Ok(new
            {
                restablecido = true,
                nuevaPassword,
                mensaje = "Acceso restablecido. Consulta el estado del correo antes de reenviar."
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("postulantes/{postulanteId:guid}/cv")]
    public async Task<IActionResult> DescargarCvPostulante(Guid postulanteId)
    {
        var cv = await _rrhhUseCase.ObtenerCvPostulanteAsync(postulanteId);
        if (cv == null || cv.Contenido.Length == 0)
            return NotFound(new { mensaje = "El postulante aún no ha adjuntado su CV." });

        return File(cv.Contenido, "application/octet-stream", cv.NombreArchivo);
    }

    [HttpGet("reporte/exportar")]
    public async Task<ActionResult<List<ReporteFilaExcelDto>>> ExportarReporte()
    {
        var reporte = await _rrhhUseCase.GenerarReporteExportacionAsync();
        return Ok(reporte);
    }
}
