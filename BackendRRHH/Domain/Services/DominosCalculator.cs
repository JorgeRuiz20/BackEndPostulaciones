using System.Text.Json;

namespace BackendRRHH.Domain.Services;

public sealed record DominosDetalle(int Numero, int? Superior, int? Inferior, int EsperadaSuperior, int EsperadaInferior, string Estado);
public sealed record DominosResultado(int Aciertos, int Incorrectos, int Incompletos, string RangoCategorico, IReadOnlyList<DominosDetalle> Ejercicios);

public static class DominosCalculator
{
    // Clave TIG-2 proporcionada para uso exclusivo del backend.
    private static readonly (int Superior, int Inferior)[] Clave = [
        (2,2),(2,1),(2,2),(3,5),(1,5),(2,1),(2,6),(6,6),(6,1),(2,4),
        (5,0),(2,6),(5,1),(3,3),(3,0),(6,5),(3,4),(5,6),(2,3),(3,6),
        (4,1),(2,4),(1,2),(6,6),(4,3),(4,2),(1,5),(3,2),(6,6),(4,4),
        (0,5),(0,3),(3,4),(6,6),(4,3),(2,5),(0,3),(2,0),(2,3),(4,1),
        (2,3),(2,3),(2,0),(3,2),(2,5),(6,6),(0,0),(5,6),(4,3),(4,0)
    ];

    public static DominosResultado Calcular(string? json)
    {
        var respuestas = new Dictionary<int, (int? Superior, int? Inferior)>();
        if (!string.IsNullOrWhiteSpace(json))
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Respuestas de dominó inválidas.");
            foreach (var item in doc.RootElement.EnumerateObject())
            {
                if (!int.TryParse(item.Name, out var numero) || numero < 1 || numero > 50 || item.Value.ValueKind != JsonValueKind.Object) continue;
                int? Leer(string nombre) => item.Value.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && n is >= 0 and <= 6 ? n : null;
                respuestas[numero] = (Leer("superior"), Leer("inferior"));
            }
        }
        var detalles = Clave.Select((esperada, i) => {
            var respuesta = respuestas.GetValueOrDefault(i + 1);
            var estado = respuesta.Superior is null || respuesta.Inferior is null ? "Incompleto" : respuesta == esperada ? "Correcto" : "Incorrecto";
            return new DominosDetalle(i + 1, respuesta.Superior, respuesta.Inferior, esperada.Superior, esperada.Inferior, estado);
        }).ToArray();
        var aciertos = detalles.Count(x => x.Estado == "Correcto");
        return new(aciertos, detalles.Count(x => x.Estado == "Incorrecto"), detalles.Count(x => x.Estado == "Incompleto"), ObtenerRangoCategorico(aciertos), detalles);
    }

    public static string ObtenerRangoCategorico(int aciertos) => aciertos switch
    {
        <= 4 => "Inferior",
        <= 8 => "Normal Inferior",
        <= 13 => "Normal Promedio",
        <= 17 => "Normal Alto",
        _ => "Alto"
    };
}
