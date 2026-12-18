using BackendRRHH.Domain.Enums;
using BackendRRHH.Domain.Services;

namespace BackendRRHH.Application.DTOs;

public class PostulanteResumenDto
{
    public string? TipoPostulante { get; set; }
    public string? AreaTrabajo { get; set; }
    public string? FuenteReclutamiento { get; set; }
    public string? Genero { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Celular { get; set; }
    public string? Encargado { get; set; }
    public string Modalidad { get; set; } = "Postulante";
    public string? CodigoTrabajador { get; set; }
    public string? MotivoCambio { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
    public DateTime? FechaInicioEvaluacion { get; set; }
    public Guid Id { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string ProcesoId { get; set; } = string.Empty;
    public string EstadoGeneral { get; set; } = "No iniciado"; // No iniciado, En proceso, Completado
    public int PruebasPendientes { get; set; }
    public int PruebasEnCurso { get; set; }
    public int PruebasCompletadas { get; set; }
    public int TotalPruebas { get; set; }
    public DateTime? FechaEnvioCorreo { get; set; }
    public string EstadoEnvioCorreo { get; set; } = "Pendiente";
    public DateTime FechaCreacion { get; set; }
    public bool TieneCv { get; set; }
    public string? NombreArchivoCv { get; set; }
}

public class AsignacionPruebaConfig
{
    public string CodigoPrueba { get; set; } = string.Empty;
    public int MinutosDuracion { get; set; } = 20;
}

public class CrearPostulanteRequest
{
    public string? TipoPostulante { get; set; }
    public string? AreaTrabajo { get; set; }
    public string? FuenteReclutamiento { get; set; }
    public string? Genero { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Encargado { get; set; }
    public string? Modalidad { get; set; }
    public string? CodigoTrabajador { get; set; }
    public string? MotivoCambio { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string? ProcesoId { get; set; }
    public List<AsignacionPruebaConfig> Pruebas { get; set; } = new();
    public bool EnviarCorreoInmediato { get; set; } = true;
}

public class DetallePostulanteDto
{
    public string? TipoPostulante { get; set; }
    public string? AreaTrabajo { get; set; }
    public string? FuenteReclutamiento { get; set; }
    public string? Genero { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Celular { get; set; }
    public string? Encargado { get; set; }
    public string Modalidad { get; set; } = "Postulante";
    public string? CodigoTrabajador { get; set; }
    public string? MotivoCambio { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
    public DateTime? FechaInicioEvaluacion { get; set; }
    public Guid Id { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string ProcesoId { get; set; } = string.Empty;
    public bool AccesoBloqueado { get; set; }
    public DateTime? FechaEnvioCorreo { get; set; }
    public bool TieneCv { get; set; }
    public string? NombreArchivoCv { get; set; }
    public List<DetalleEvaluacionPostulanteDto> Evaluaciones { get; set; } = new();
}

public class DetalleEvaluacionPostulanteDto
{
    public Guid Id { get; set; }
    public string CodigoPrueba { get; set; } = string.Empty;
    public string TituloPrueba { get; set; } = string.Empty;
    public TipoPrueba TipoPrueba { get; set; }
    public EstadoEvaluacion Estado { get; set; }
    public int MinutosDuracion { get; set; }
    public double MinutosUtilizados { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public CondicionCierre? CondicionCierre { get; set; }
    public string? RespuestasJson { get; set; }
    public string? ResultadoResumen { get; set; }
    public int? PuntajeTotal { get; set; }
    public DiscResultado? AnalisisDisc { get; set; }
    public DominosResultado? AnalisisDominos { get; set; }
    public InstruccionesResultado? AnalisisInstrucciones { get; set; }
    public WaisResultado? AnalisisWais { get; set; }
}

public class ReporteFilaExcelDto
{
    public Guid PostulanteId { get; set; }
    public string Modalidad { get; set; } = "Postulante";
    public string? CodigoTrabajador { get; set; }
    public string? MotivoCambio { get; set; }
    public string? AreaTrabajo { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string Proceso { get; set; } = string.Empty;
    public string Prueba { get; set; } = string.Empty;
    public string TipoPrueba { get; set; } = string.Empty;
    public string EstadoPrueba { get; set; } = string.Empty;
    public string FechaInicio { get; set; } = string.Empty;
    public string FechaFin { get; set; } = string.Empty;
    public double MinutosUtilizados { get; set; }
    public string CondicionCierre { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public DiscResultado? AnalisisDisc { get; set; }
    public DominosResultado? AnalisisDominos { get; set; }
    public InstruccionesResultado? AnalisisInstrucciones { get; set; }
    public WaisResultado? AnalisisWais { get; set; }
}
