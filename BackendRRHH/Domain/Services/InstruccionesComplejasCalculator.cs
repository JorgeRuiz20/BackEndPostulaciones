using System.Text.Json;
using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Domain.Services;

public class InstruccionesFilaDetalle
{
    public int Fila { get; set; }
    public string CantidadTexto { get; set; } = string.Empty;
    public int Monto { get; set; }
    public string ClaseSeguro { get; set; } = string.Empty;
    public string FechaTexto { get; set; } = string.Empty;
    public bool EsperadoC1 { get; set; }
    public bool EsperadoC2 { get; set; }
    public bool EsperadoC3 { get; set; }
    public bool MarcadoC1 { get; set; }
    public bool MarcadoC2 { get; set; }
    public bool MarcadoC3 { get; set; }
    public string EstadoC1 { get; set; } = string.Empty; // Acierto | Sin marca OK | Error | Omisión
    public string EstadoC2 { get; set; } = string.Empty;
    public string EstadoC3 { get; set; } = string.Empty;
}

public class InstruccionesResultado
{
    public int Aciertos { get; set; }
    public int TotalEsperadas { get; set; }
    public int MarcasRealizadas { get; set; }
    public int Errores { get; set; }
    public int Omisiones { get; set; }
    public int PuntajeBruto => Errores + Omisiones;
    public string Categoria { get; set; } = string.Empty;
    public string PercentilUniversitarios { get; set; } = "-";
    public string PercentilEscuelaMedia { get; set; } = "-";
    public string InterpretacionBaremo { get; set; } = string.Empty;
    public List<InstruccionesFilaDetalle> DetalleFilas { get; set; } = new();
}

public static class InstruccionesComplejasCalculator
{
    // Baremos oficiales del manual Dr. Mariano Yela (página 4 del PDF)
    private static readonly Dictionary<int, (string Univ, string EscMedia)> BaremoOficial = new()
    {
        [0] = ("99", "99"), [1] = ("98", "98"), [2] = ("93", "96"), [3] = ("91", "94"),
        [4] = ("87", "91"), [5] = ("80", "89"), [6] = ("75", "85"), [7] = ("72", "82"),
        [8] = ("69", "76"), [9] = ("67", "75"), [10] = ("54", "69"),
        [11] = ("49", "63"), [12] = ("44", "58"), [13] = ("34", "52"), [14] = ("25", "46"), [15] = ("15", "41"),
        [16] = ("14", "35"), [17] = ("10", "27"), [18] = ("9", "20"), [19] = ("6", "14"), [20] = ("5", "11"),
        [21] = ("3", "7"), [22] = ("2", "6"), [23] = ("1", "4"), [24] = ("-", "3"), [25] = ("-", "3"),
        [26] = ("-", "2"), [27] = ("-", "2"), [28] = ("-", "1")
    };

    public static InstruccionesResultado Calcular(string? respuestasJson, List<ItemInstruccionCompleja> items)
    {
        var res = new InstruccionesResultado();
        var marcasUsuario = new Dictionary<int, HashSet<int>>();

        if (!string.IsNullOrWhiteSpace(respuestasJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(respuestasJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (!int.TryParse(prop.Name, out int fila)) continue;
                        if (prop.Value.ValueKind != JsonValueKind.Object) continue;
                        var cols = new HashSet<int>();
                        if (prop.Value.TryGetProperty("c1", out var c1) && c1.ValueKind == JsonValueKind.True) cols.Add(1);
                        if (prop.Value.TryGetProperty("c2", out var c2) && c2.ValueKind == JsonValueKind.True) cols.Add(2);
                        if (prop.Value.TryGetProperty("c3", out var c3) && c3.ValueKind == JsonValueKind.True) cols.Add(3);
                        marcasUsuario[fila] = cols;
                    }
                }
            }
            catch
            {
                // Ignorar JSON malformado
            }
        }

        int ultimaFilaMarcada = 0;

        foreach (var item in items.OrderBy(i => i.Fila))
        {
            var usuarioCols = marcasUsuario.TryGetValue(item.Fila, out var set) ? set : new HashSet<int>();
            if (usuarioCols.Count > 0) ultimaFilaMarcada = item.Fila;

            // Regla Columna 1: Incendios o Accidentes, 1500..4500 inclusive, 15/03/1916 .. 10/05/1917
            bool espC1 = (item.ClaseSeguro == "Incendios" || item.ClaseSeguro == "Accidentes")
                      && item.Monto >= 1500 && item.Monto <= 4500
                      && item.Fecha >= new DateTime(1916, 3, 15) && item.Fecha <= new DateTime(1917, 5, 10);

            // Regla Columna 2: Vida o Accidentes, hasta 3000 inclusive, 15/10/1916 .. 20/08/1917
            bool espC2 = (item.ClaseSeguro == "Vida" || item.ClaseSeguro == "Accidentes")
                      && item.Monto <= 3000
                      && item.Fecha >= new DateTime(1916, 10, 15) && item.Fecha <= new DateTime(1917, 8, 20);

            // Regla Columna 3: Incendios o Vida, 2000..5000 inclusive, 10/02/1916 .. 15/06/1917
            bool espC3 = (item.ClaseSeguro == "Incendios" || item.ClaseSeguro == "Vida")
                      && item.Monto >= 2000 && item.Monto <= 5000
                      && item.Fecha >= new DateTime(1916, 2, 10) && item.Fecha <= new DateTime(1917, 6, 15);

            bool m1 = usuarioCols.Contains(1);
            bool m2 = usuarioCols.Contains(2);
            bool m3 = usuarioCols.Contains(3);

            string st1 = EvaluarColumna(espC1, m1, res);
            string st2 = EvaluarColumna(espC2, m2, res);
            string st3 = EvaluarColumna(espC3, m3, res);

            res.DetalleFilas.Add(new InstruccionesFilaDetalle
            {
                Fila = item.Fila,
                CantidadTexto = item.CantidadTexto,
                Monto = item.Monto,
                ClaseSeguro = item.ClaseSeguro,
                FechaTexto = item.FechaTexto,
                EsperadoC1 = espC1,
                EsperadoC2 = espC2,
                EsperadoC3 = espC3,
                MarcadoC1 = m1,
                MarcadoC2 = m2,
                MarcadoC3 = m3,
                EstadoC1 = st1,
                EstadoC2 = st2,
                EstadoC3 = st3
            });
        }

        res.Categoria = res.PuntajeBruto switch
        {
            <= 10 => "Adecuado",
            <= 15 => "Regular",
            _ => "Inferior (Contraindicado)"
        };

        if (BaremoOficial.TryGetValue(res.PuntajeBruto, out var perc))
        {
            res.PercentilUniversitarios = perc.Univ;
            res.PercentilEscuelaMedia = perc.EscMedia;
        }
        else
        {
            res.PercentilUniversitarios = "-";
            res.PercentilEscuelaMedia = "-";
        }

        // Referencia cualitativa del manual (páginas 3-4)
        bool llegoAlFinal = ultimaFilaMarcada >= 23;
        res.InterpretacionBaremo = (res.MarcasRealizadas, res.Errores, res.Omisiones, llegoAlFinal) switch
        {
            (0, _, _, _) => "Sin marcas registradas: la prueba fue finalizada sin responder ningún ítem.",
            (_, 0, 0, _) => "Completo sin errores: capaz de comprender, interpretar y ejecutar de manera correcta órdenes o instrucciones.",
            (_, <= 3, <= 3, true) => "Completo con errores mínimos: esfuerzo concentrado con errores que no afectan de manera importante la calidad final.",
            (_, 0, > 0, false) => "Incompleto sin errores: prioriza la precisión sobre la cantidad; trabaja poco pero correctamente.",
            (_, _, _, true) when res.PuntajeBruto > 10 => "Completo con gran cantidad de errores: abarca la lista pero comete numerosos errores u omisiones bajo presión.",
            _ when res.PuntajeBruto > 15 => "Incompleto con gran cantidad de errores: dificultad significativa para sostener atención y ejecutar múltiples criterios.",
            _ => "Ejecución parcial con margen de mejora en precisión o velocidad de seguimiento de instrucciones."
        };

        return res;
    }

    public static string FormatearResumen(InstruccionesResultado res)
    {
        return $"Categoría: {res.Categoria} | Puntaje Bruto: {res.PuntajeBruto} (Aciertos: {res.Aciertos}/{res.TotalEsperadas}, Errores: {res.Errores}, Omisiones: {res.Omisiones}) | P.S. Univ: {res.PercentilUniversitarios}, Esc. Media: {res.PercentilEscuelaMedia}";
    }

    private static string EvaluarColumna(bool esperado, bool marcado, InstruccionesResultado res)
    {
        if (esperado) res.TotalEsperadas++;
        if (marcado) res.MarcasRealizadas++;

        if (esperado && marcado)
        {
            res.Aciertos++;
            return "Acierto";
        }
        if (!esperado && !marcado)
        {
            return "Sin marca OK";
        }
        if (esperado && !marcado)
        {
            res.Omisiones++;
            return "Omisión";
        }
        res.Errores++;
        return "Error";
    }
}
