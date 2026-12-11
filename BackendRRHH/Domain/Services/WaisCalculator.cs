using System.Text.Json;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Domain.Enums;

namespace BackendRRHH.Domain.Services;

public class WaisItemDetalle
{
    public int Numero { get; set; }
    public string Enunciado { get; set; } = string.Empty;
    public string? AlternativaId { get; set; }
    public string? TextoSeleccionado { get; set; }
    public int PuntosObtenidos { get; set; }
    public bool Respondido { get; set; }
}

public class WaisResultado
{
    public string Subtest { get; set; } = string.Empty; // "Semejanzas (S)" | "Comprensión (CO)"
    public string BaremoEdad { get; set; } = "Edad 45:0-54:11 (Tabla A.1)";
    public int ItemsRespondidos { get; set; }
    public int TotalItems { get; set; }
    public int PuntajeDirecto { get; set; }
    public int PuntajeDirectoMaximo { get; set; } = 36;
    public int PuntajeEscalar { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public List<WaisItemDetalle> DetalleItems { get; set; } = new();
}

public static class WaisCalculator
{
    public static WaisResultado CalcularAnalogias(string? respuestasJson, List<ItemAnalogiaWais> items)
    {
        var respuestas = ParsearRespuestas(respuestasJson);
        var res = new WaisResultado
        {
            Subtest = "Semejanzas (S)",
            TotalItems = items.Count,
            PuntajeDirectoMaximo = items.Count * 2
        };

        foreach (var item in items.OrderBy(i => i.Numero))
        {
            respuestas.TryGetValue(item.Numero.ToString(), out var sel);
            var alt = !string.IsNullOrWhiteSpace(sel)
                ? item.Alternativas.FirstOrDefault(a =>
                    string.Equals(a.Id, sel, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.Texto, sel, StringComparison.OrdinalIgnoreCase))
                : null;

            int pts = alt?.Puntos ?? 0;
            bool respondido = alt != null;
            if (respondido) res.ItemsRespondidos++;
            res.PuntajeDirecto += pts;

            res.DetalleItems.Add(new WaisItemDetalle
            {
                Numero = item.Numero,
                Enunciado = $"¿En qué se parecen {item.Concepto1} y {item.Concepto2}?",
                AlternativaId = alt?.Id,
                TextoSeleccionado = alt?.Texto ?? (string.IsNullOrWhiteSpace(sel) ? null : sel),
                PuntosObtenidos = pts,
                Respondido = respondido
            });
        }

        res.PuntajeEscalar = ConvertirEscalarSemejanzas(res.PuntajeDirecto);
        res.Categoria = ClasificarEscalar(res.PuntajeEscalar);
        res.Descripcion = DescribirEscalar(res.PuntajeEscalar);
        return res;
    }

    public static WaisResultado CalcularComprension(string? respuestasJson, List<ItemComprensionWais> items)
    {
        var respuestas = ParsearRespuestas(respuestasJson);
        var res = new WaisResultado
        {
            Subtest = "Comprensión (CO)",
            TotalItems = items.Count,
            PuntajeDirectoMaximo = items.Count * 2
        };

        foreach (var item in items.OrderBy(i => i.Numero))
        {
            respuestas.TryGetValue(item.Numero.ToString(), out var sel);
            var alt = !string.IsNullOrWhiteSpace(sel)
                ? item.Alternativas.FirstOrDefault(a =>
                    string.Equals(a.Id, sel, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.Texto, sel, StringComparison.OrdinalIgnoreCase))
                : null;

            int pts = alt?.Puntos ?? 0;
            bool respondido = alt != null;
            if (respondido) res.ItemsRespondidos++;
            res.PuntajeDirecto += pts;

            res.DetalleItems.Add(new WaisItemDetalle
            {
                Numero = item.Numero,
                Enunciado = item.Pregunta,
                AlternativaId = alt?.Id,
                TextoSeleccionado = alt?.Texto ?? (string.IsNullOrWhiteSpace(sel) ? null : sel),
                PuntosObtenidos = pts,
                Respondido = respondido
            });
        }

        res.PuntajeEscalar = ConvertirEscalarComprension(res.PuntajeDirecto);
        res.Categoria = ClasificarEscalar(res.PuntajeEscalar);
        res.Descripcion = DescribirEscalar(res.PuntajeEscalar);
        return res;
    }

    /// <summary>
    /// Tabla A.1 (Edad 45:0-54:11) - Columna S (Semejanzas / Analogías).
    /// </summary>
    public static int ConvertirEscalarSemejanzas(int pd) => pd switch
    {
        <= 7 => 1,
        <= 10 => 2,
        11 => 3,
        12 => 4,
        13 => 5,
        <= 15 => 6,
        16 => 7,
        <= 18 => 8,
        19 => 9,
        <= 21 => 10,
        <= 23 => 11,
        24 => 12,
        25 => 13,
        <= 27 => 14,
        28 => 15,
        29 => 16,
        30 => 17,
        31 => 18,
        _ => 19 // 32-36
    };

    /// <summary>
    /// Tabla A.1 (Edad 45:0-54:11) - Columna CO (Comprensión).
    /// </summary>
    public static int ConvertirEscalarComprension(int pd) => pd switch
    {
        <= 2 => 1,
        <= 4 => 2,
        <= 8 => 3,
        <= 11 => 4,
        12 => 5,
        <= 15 => 6,
        <= 17 => 7,
        <= 19 => 8,
        20 => 9,
        <= 23 => 10,
        24 => 11,
        25 => 12,
        <= 27 => 13,
        28 => 14,
        29 => 15,
        <= 31 => 16,
        <= 33 => 17,
        34 => 18,
        _ => 19 // 35-36
    };

    public static string ClasificarEscalar(int escalar) => escalar switch
    {
        >= 16 => "Muy superior",
        >= 13 => "Superior",
        >= 11 => "Esperado a favorable",
        >= 8 => "Promedio",
        >= 6 => "Por debajo del promedio",
        >= 4 => "Inferior al promedio",
        _ => "Significativamente inferior"
    };

    public static string DescribirEscalar(int escalar) => escalar switch
    {
        >= 16 => "Presenta una elevada capacidad para establecer relaciones conceptuales, identificar similitudes y desarrollar razonamiento abstracto.",
        >= 13 => "Evidencia un desempeño cognitivo superior, destacando por su capacidad de análisis, razonamiento, aprendizaje y resolución de problemas.",
        >= 11 => "Presenta un nivel de desempeño cognitivo esperado a favorable, con recursos adecuados para comprender instrucciones, procesar información y desarrollar actividades laborales.",
        >= 8 => "Evidencia un desempeño dentro del rango promedio, con recursos cognitivos funcionales para comprender instrucciones, procesar información y desarrollar actividades relacionadas con el área evaluada.",
        >= 6 => "Presenta un desempeño por debajo del promedio en la habilidad evaluada, pudiendo requerir mayor tiempo, orientación o práctica para desarrollar tareas que demanden dicha capacidad.",
        >= 4 => "Presenta un desempeño inferior al promedio en el área evaluada, por lo que podría requerir orientación y práctica para fortalecer esta habilidad en el entorno laboral.",
        _ => "Evidencia un desempeño significativamente inferior al promedio en la habilidad evaluada. Podría requerir mayor acompañamiento, instrucciones estructuradas y tiempo adicional para desarrollar actividades que demanden dicha capacidad."
    };

    public static string FormatearResumen(WaisResultado r)
    {
        return $"{r.Subtest}: PD {r.PuntajeDirecto}/{r.PuntajeDirectoMaximo} | PE {r.PuntajeEscalar} ({r.Categoria}) | {r.ItemsRespondidos}/{r.TotalItems} ítems";
    }

    private static Dictionary<string, string> ParsearRespuestas(string? json)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return dict;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return dict;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                    dict[prop.Name] = prop.Value.GetString() ?? string.Empty;
            }
        }
        catch
        {
            // JSON inválido o legado: se trata como sin respuestas válidas
        }
        return dict;
    }
}
