namespace BackendRRHH.Domain.Entities;

public class SolicitudPostulacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Genero { get; set; }
    public string TipoPostulante { get; set; } = "Administrativo";
    public string AreaTrabajo { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string FuenteReclutamiento { get; set; } = "PORTAL WEB HIALPESA";
    public string Estado { get; set; } = "Pendiente"; // Pendiente | Aprobada | Rechazada
    public string? MotivoRechazo { get; set; }
    public int RechazosConsecutivos { get; set; } = 0;
    public DateTime? BloqueoHasta { get; set; }
    public Guid? RevisadoPorUsuarioId { get; set; }
    public string? RevisadoPorNombre { get; set; }
    public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;
    public DateTime? FechaRevision { get; set; }
    public Guid? PostulanteCreadoId { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
