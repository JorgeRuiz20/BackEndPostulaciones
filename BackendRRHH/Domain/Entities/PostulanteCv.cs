namespace BackendRRHH.Domain.Entities;

public class PostulanteCv
{
    public Guid PostulanteId { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string TipoMime { get; set; } = string.Empty;
    public int TamanoBytes { get; set; }
    public byte[] Contenido { get; set; } = Array.Empty<byte>();
    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;
}
