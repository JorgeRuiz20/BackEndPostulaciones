using BackendRRHH.Domain.Enums;

namespace BackendRRHH.Application.DTOs;

public class EvaluacionResumenDto
{
    public Guid Id { get; set; }
    public string CodigoPrueba { get; set; } = string.Empty;
    public string TituloPrueba { get; set; } = string.Empty;
    public string DescripcionPrueba { get; set; } = string.Empty;
    public TipoPrueba TipoPrueba { get; set; }
    public EstadoEvaluacion Estado { get; set; }
    public int MinutosDuracion { get; set; }
    public int SegundosRestantes { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public double MinutosUtilizados { get; set; }
    public string? RespuestasGuardadas { get; set; }
}

public class IniciarEvaluacionResponse
{
    public Guid Id { get; set; }
    public EstadoEvaluacion Estado { get; set; }
    public DateTime? FechaInicio { get; set; }
    public int SegundosRestantes { get; set; }
    public string? RespuestasPrevias { get; set; }
}

public class GuardarAvanceRequest
{
    public string RespuestasJson { get; set; } = string.Empty;
}

public class FinalizarEvaluacionRequest
{
    public string? RespuestasJson { get; set; }
    public bool PorVencimiento { get; set; } = false;
}

public class EstadoGeneralPostulanteDto
{
    public Guid PostulanteId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public int TotalAsignadas { get; set; }
    public int TotalCompletadas { get; set; }
    public int TotalPendientes { get; set; }
    public int TotalEnCurso { get; set; }
    public bool ProcesoFinalizado { get; set; }
    public List<EvaluacionResumenDto> Evaluaciones { get; set; } = new();
}
