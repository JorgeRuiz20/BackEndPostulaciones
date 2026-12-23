namespace BackendRRHH.Application.DTOs;

public class CrearSolicitudPublicaRequest
{
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Genero { get; set; }
    public string TipoPostulante { get; set; } = "Administrativo";
    public string AreaTrabajo { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string FuenteReclutamiento { get; set; } = "PORTAL WEB HIALPESA";
    /// <summary>Campo honeypot anti-bot; debe llegar vacío.</summary>
    public string? Website { get; set; }
}

public class ValidacionDniResponse
{
    public bool Permitido { get; set; }
    public string Codigo { get; set; } = "OK"; // OK | INVALIDO | EXISTE_ACTIVO | SOLICITUD_PENDIENTE | BLOQUEADO_TEMPORAL
    public string Mensaje { get; set; } = string.Empty;
    public DateTime? BloqueoHasta { get; set; }
}

public class SolicitudPostulacionDto
{
    public Guid Id { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Genero { get; set; }
    public string TipoPostulante { get; set; } = "Administrativo";
    public string AreaTrabajo { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string FuenteReclutamiento { get; set; } = string.Empty;
    public string Estado { get; set; } = "Pendiente";
    public string? MotivoRechazo { get; set; }
    public int RechazosConsecutivos { get; set; }
    public DateTime? BloqueoHasta { get; set; }
    public string? RevisadoPorNombre { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaRevision { get; set; }
    public Guid? PostulanteCreadoId { get; set; }
}

public class AprobarSolicitudRequest
{
    public string TipoPostulante { get; set; } = "Administrativo";
    public List<AsignacionPruebaConfig> Pruebas { get; set; } = new();
}

public class RechazarSolicitudRequest
{
    public string Motivo { get; set; } = string.Empty;
}

public class AccionSolicitudResponse
{
    public bool Exitoso { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public bool CorreoEnviado { get; set; }
    public Guid? PostulanteCreadoId { get; set; }
    public DateTime? BloqueoHasta { get; set; }
    public int RechazosConsecutivos { get; set; }
}
