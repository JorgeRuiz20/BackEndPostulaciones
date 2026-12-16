using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Postulante")]
public class PostulanteController : ControllerBase
{
    private readonly IEvaluacionesPostulanteUseCase _evaluacionesUseCase;
    private readonly IPostulanteRepository _postulanteRepo;

    public PostulanteController(IEvaluacionesPostulanteUseCase evaluacionesUseCase, IPostulanteRepository postulanteRepo)
    {
        _evaluacionesUseCase = evaluacionesUseCase;
        _postulanteRepo = postulanteRepo;
    }

    [HttpGet("mi-ficha/{postulanteId:guid}")]
    public async Task<IActionResult> ObtenerMiFicha(Guid postulanteId)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        var p = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (p == null) return NotFound(new { mensaje = "Postulante no encontrado." });
        bool completa = p.FechaNacimiento.HasValue
            && !string.IsNullOrWhiteSpace(p.FormacionAcademica)
            && !string.IsNullOrWhiteSpace(p.Especialidad)
            && !string.IsNullOrWhiteSpace(p.Celular);
        return Ok(new
        {
            fechaNacimiento = p.FechaNacimiento?.ToString("yyyy-MM-dd"),
            formacionAcademica = p.FormacionAcademica,
            especialidad = p.Especialidad,
            celular = p.Celular,
            fichaCompleta = completa
        });
    }

    [HttpPost("mi-ficha/{postulanteId:guid}")]
    public async Task<IActionResult> GuardarMiFicha(Guid postulanteId, [FromBody] FichaPostulanteRequest req)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        if (!req.FechaNacimiento.HasValue)
            return BadRequest(new { mensaje = "La fecha de nacimiento es obligatoria." });
        if (req.FechaNacimiento.Value > DateTime.UtcNow.AddYears(-16) || req.FechaNacimiento.Value < DateTime.UtcNow.AddYears(-100))
            return BadRequest(new { mensaje = "La fecha de nacimiento ingresada no es válida." });
        if (!BackendRRHH.Application.Services.ValidacionEntrada.EsCelularValido(req.Celular))
            return BadRequest(new { mensaje = "El número de celular debe tener 9 dígitos y empezar con 9." });
        if (!BackendRRHH.Application.Services.ValidacionEntrada.EsTextoSeguro(req.FormacionAcademica, 2, 100) ||
            !BackendRRHH.Application.Services.ValidacionEntrada.EsTextoSeguro(req.Especialidad, 2, 150))
            return BadRequest(new { mensaje = "Formación académica y especialidad deben ser válidos." });

        var p = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (p == null) return NotFound(new { mensaje = "Postulante no encontrado." });

        p.FechaNacimiento = req.FechaNacimiento.Value.Date;
        p.FormacionAcademica = req.FormacionAcademica.Trim().ToUpperInvariant();
        p.Especialidad = req.Especialidad.Trim().ToUpperInvariant();
        p.Celular = req.Celular.Trim();
        await _postulanteRepo.ActualizarAsync(p);
        return Ok(new { fichaCompleta = true });
    }

    [HttpGet("mis-evaluaciones/{postulanteId:guid}")]
    public async Task<ActionResult<EstadoGeneralPostulanteDto>> ObtenerMisEvaluaciones(Guid postulanteId)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        try
        {
            var resultado = await _evaluacionesUseCase.ObtenerMisEvaluacionesAsync(postulanteId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("evaluacion/{evaluacionId:guid}/iniciar")]
    public async Task<ActionResult<IniciarEvaluacionResponse>> IniciarEvaluacion(Guid evaluacionId, [FromQuery] Guid postulanteId)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        try
        {
            var resultado = await _evaluacionesUseCase.IniciarEvaluacionAsync(evaluacionId, postulanteId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("evaluacion/{evaluacionId:guid}/guardar-avance")]
    public async Task<IActionResult> GuardarAvance(Guid evaluacionId, [FromQuery] Guid postulanteId, [FromBody] GuardarAvanceRequest request)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        try
        {
            var guardado = await _evaluacionesUseCase.GuardarAvanceAsync(evaluacionId, postulanteId, request);
            return Ok(new { guardado });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("evaluacion/{evaluacionId:guid}/finalizar")]
    public async Task<IActionResult> FinalizarEvaluacion(Guid evaluacionId, [FromQuery] Guid postulanteId, [FromBody] FinalizarEvaluacionRequest request)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        try
        {
            var finalizado = await _evaluacionesUseCase.FinalizarEvaluacionAsync(evaluacionId, postulanteId, request);
            var estado = await _evaluacionesUseCase.ObtenerMisEvaluacionesAsync(postulanteId);
            return Ok(new { finalizado, procesoFinalizado = estado.ProcesoFinalizado });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("evaluacion/{evaluacionId:guid}/estado")]
    public async Task<ActionResult<EvaluacionResumenDto>> ObtenerEstadoEvaluacion(Guid evaluacionId, [FromQuery] Guid postulanteId)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        try
        {
            var resultado = await _evaluacionesUseCase.ObtenerEstadoEvaluacionAsync(evaluacionId, postulanteId);
            return Ok(resultado);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
    private bool EsPostulanteActual(Guid postulanteId) =>
        Guid.TryParse(User.FindFirst("postulanteId")?.Value, out var autenticado) && autenticado == postulanteId;
}

public class FichaPostulanteRequest
{
    public DateTime? FechaNacimiento { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Celular { get; set; }
}
