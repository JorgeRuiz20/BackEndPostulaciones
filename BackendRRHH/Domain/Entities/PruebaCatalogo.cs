using BackendRRHH.Domain.Enums;

namespace BackendRRHH.Domain.Entities;

public class PruebaCatalogo
{
    public string Codigo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public TipoPrueba TipoPrueba { get; set; }
    public int MinutosSugeridos { get; set; } = 20;
    public int TotalItems { get; set; }
    public string Instrucciones { get; set; } = string.Empty;
    public object? ContenidoEstructurado { get; set; }
}
