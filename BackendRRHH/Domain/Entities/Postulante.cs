namespace BackendRRHH.Domain.Entities;

public class Postulante
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string? TipoPostulante { get; set; }
    public string? AreaTrabajo { get; set; }
    public string? FuenteReclutamiento { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? FormacionAcademica { get; set; }
    public string? Especialidad { get; set; }
    public string? Celular { get; set; }
    public string? Encargado { get; set; }
    public string Modalidad { get; set; } = "Postulante";
    public string? CodigoTrabajador { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
    public string ProcesoId { get; set; } = "PROC-2026-01";
    public string TokenAcceso { get; set; } = Guid.NewGuid().ToString("N");
    public string Password { get; set; } = string.Empty;
    public DateTime? FechaEnvioCorreo { get; set; }
    public string EstadoEnvioCorreo { get; set; } = "Pendiente";
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public bool Activo { get; set; } = true;

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
