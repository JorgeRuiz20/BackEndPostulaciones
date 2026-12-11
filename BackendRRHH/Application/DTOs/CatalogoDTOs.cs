using BackendRRHH.Domain.Enums;

namespace BackendRRHH.Application.DTOs;

public class PruebaCatalogoDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public TipoPrueba TipoPrueba { get; set; }
    public int MinutosSugeridos { get; set; }
    public int TotalItems { get; set; }
    public string Instrucciones { get; set; } = string.Empty;
    public object? Contenido { get; set; }
}

public class ItemWaisAlternativa
{
    public string Id { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public int Puntos { get; set; }
}

public class ItemAnalogiaWais
{
    public int Numero { get; set; }
    public string Concepto1 { get; set; } = string.Empty;
    public string Concepto2 { get; set; } = string.Empty;
    public List<ItemWaisAlternativa> Alternativas { get; set; } = new();
}

public class ItemComprensionWais
{
    public int Numero { get; set; }
    public string Pregunta { get; set; } = string.Empty;
    public List<ItemWaisAlternativa> Alternativas { get; set; } = new();
}

public class ItemDiscPalabra
{
    public string Palabra { get; set; } = string.Empty;
    public string Factor { get; set; } = string.Empty; // D, I, S, C, N (referencia MÁS)
    public string FactorMas { get; set; } = string.Empty; // D, I, S, C, N
    public string FactorMenos { get; set; } = string.Empty; // D, I, S, C, N
}

public class GrupoDisc
{
    public int Numero { get; set; }
    public List<ItemDiscPalabra> Palabras { get; set; } = new();
}

public class ItemDominosTig
{
    public int Numero { get; set; }
    public int PaginaCuadernillo { get; set; }
    public string ImagenUrl { get; set; } = string.Empty;
    public int? RespuestaCorrectaSuperior { get; set; }
    public int? RespuestaCorrectaInferior { get; set; }
}

public class ItemWartegg
{
    public int CuadroNumero { get; set; }
    public string EstimuloImagenUrl { get; set; } = string.Empty;
    public string DescripcionEstimulo { get; set; } = string.Empty;
}

public class ItemInstruccionCompleja
{
    public int Fila { get; set; }
    public string CantidadTexto { get; set; } = string.Empty;
    public int Monto { get; set; }
    public string ClaseSeguro { get; set; } = string.Empty;
    public string FechaTexto { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
}

public class AreaConPuestosDto
{
    public string Nombre { get; set; } = string.Empty;
    public List<string> Puestos { get; set; } = new();
}

public class CatalogoAreasPuestosDto
{
    public List<AreaConPuestosDto> Areas { get; set; } = new();
    public List<string> TodosLosPuestos { get; set; } = new();
}
