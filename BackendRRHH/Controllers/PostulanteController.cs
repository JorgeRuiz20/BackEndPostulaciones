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
        var cv = await _postulanteRepo.ObtenerCvPorPostulanteIdAsync(postulanteId);
        bool completa = p.FechaNacimiento.HasValue
            && !string.IsNullOrWhiteSpace(p.FormacionAcademica)
            && !string.IsNullOrWhiteSpace(p.Especialidad)
            && !string.IsNullOrWhiteSpace(p.Celular);
        return Ok(new
        {
            fechaNacimiento = p.FechaNacimiento?.ToString("yyyy-MM-dd"),
            genero = p.Genero,
            formacionAcademica = p.FormacionAcademica,
            especialidad = p.Especialidad,
            celular = p.Celular,
            tieneCv = cv != null,
            nombreArchivoCv = cv?.NombreArchivo,
            modalidad = p.Modalidad,
            fichaCompleta = completa
        });
    }

    [HttpPost("mi-cv/{postulanteId:guid}")]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> SubirMiCv(Guid postulanteId, IFormFile? archivo)
    {
        if (!EsPostulanteActual(postulanteId)) return Forbid();
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { mensaje = "Debes adjuntar tu CV en formato PDF o Word." });
        if (archivo.Length > 5 * 1024 * 1024)
            return BadRequest(new { mensaje = "El CV no debe superar los 5 MB." });

        var ext = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();
        if (ext != ".pdf" && ext != ".doc" && ext != ".docx")
            return BadRequest(new { mensaje = "Formato no permitido. Solo se aceptan archivos PDF (.pdf) o Word (.doc, .docx)." });

        var p = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (p == null) return NotFound(new { mensaje = "Postulante no encontrado." });

        using var ms = new MemoryStream();
        await archivo.CopyToAsync(ms);
        var bytes = ms.ToArray();

        if (!EsFirmaCvValida(ext, bytes))
            return BadRequest(new { mensaje = "El archivo no corresponde a un documento PDF o Word válido." });

        var mime = ext switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/msword"
        };
        var nombreFinal = $"CV_{p.Dni}_{p.Nombres}_{p.Apellidos}"
            .Replace(" ", "_")
            .Replace("/", "_")
            .Replace("\\", "_");
        if (nombreFinal.Length > 180) nombreFinal = nombreFinal[..180];
        nombreFinal += ext;

        await _postulanteRepo.GuardarCvAsync(new BackendRRHH.Domain.Entities.PostulanteCv
        {
            PostulanteId = p.Id,
            NombreArchivo = nombreFinal,
            TipoMime = mime,
            TamanoBytes = bytes.Length,
            Contenido = bytes,
            FechaSubida = DateTime.UtcNow
        });

        return Ok(new { tieneCv = true, nombreArchivoCv = nombreFinal });
    }

    private static bool EsFirmaCvValida(string ext, byte[] bytes)
    {
        if (bytes.Length < 4) return false;
        if (ext == ".pdf")
            return bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46; // %PDF
        if (ext == ".docx")
            return bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04; // PK..
        if (ext == ".doc")
            return bytes[0] == 0xD0 && bytes[1] == 0xCF && bytes[2] == 0x11 && bytes[3] == 0xE0; // OLE2
        return false;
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
        if (!string.IsNullOrWhiteSpace(req.Genero))
            p.Genero = req.Genero.Trim().ToUpperInvariant();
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
    public string? Genero { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Celular { get; set; }
}
