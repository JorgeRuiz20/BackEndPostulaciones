namespace BackendRRHH.Domain.Entities;

public class CambioPuesto
{
    public Guid PostulanteId { get; set; }
    public string CodigoTrabajador { get; set; } = string.Empty;
    public string Motivo { get; set; } = "Cambio de Puesto";
    public string? AreaActual { get; set; }
    public string PuestoActual { get; set; } = string.Empty;
    public string AreaDestino { get; set; } = string.Empty;
    public string PuestoDestino { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public Postulante? Postulante { get; set; }
}
