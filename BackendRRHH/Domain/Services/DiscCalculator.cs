using System.Globalization;
using System.Text;
using System.Text.Json;
using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Domain.Services;

public class DiscGrupoDetalle
{
    public int Grupo { get; set; }
    public string? PalabraMas { get; set; }
    public string? FactorMas { get; set; }
    public string? PalabraMenos { get; set; }
    public string? FactorMenos { get; set; }
    public bool Valido { get; set; }
}

public class DiscResultado
{
    public int DMas { get; set; }
    public int IMas { get; set; }
    public int SMas { get; set; }
    public int CMas { get; set; }
    public int NMas { get; set; }

    public int DMenos { get; set; }
    public int IMenos { get; set; }
    public int SMenos { get; set; }
    public int CMenos { get; set; }
    public int NMenos { get; set; }

    public int TotalMas => DMas + IMas + SMas + CMas + NMas;
    public int TotalMenos => DMenos + IMenos + SMenos + CMenos + NMenos;

    public int DifD => DMas - DMenos;
    public int DifI => IMas - IMenos;
    public int DifS => SMas - SMenos;
    public int DifC => CMas - CMenos;

    public int SegD { get; set; }
    public int SegI { get; set; }
    public int SegS { get; set; }
    public int SegC { get; set; }

    public string RangoSegD { get; set; } = string.Empty;
    public string RangoSegI { get; set; } = string.Empty;
    public string RangoSegS { get; set; } = string.Empty;
    public string RangoSegC { get; set; } = string.Empty;

    public string CodigoSegmento => ValidoParaPerfil ? $"{SegD}{SegI}{SegS}{SegC}" : string.Empty;
    public string PatronClasico { get; set; } = string.Empty;
    public string MensajeValidacion { get; set; } = string.Empty;
    public bool RequiereValidacion { get; set; }
    public bool ValidoParaPerfil { get; set; }
    public int GruposCompletos { get; set; }
    public int TotalGrupos { get; set; }
    public List<DiscGrupoDetalle> DetalleGrupos { get; set; } = new();
    public DiscPerfilClasicoInfo? FichaPerfil { get; set; }
}

public static class DiscCalculator
{
    public static DiscResultado Calcular(string? respuestasJson, List<GrupoDisc> grupos)
    {
        var res = new DiscResultado
        {
            TotalGrupos = grupos.Count
        };

        var respuestasPorGrupo = new Dictionary<int, (string? Mas, string? Menos)>();

        if (!string.IsNullOrWhiteSpace(respuestasJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(respuestasJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (!int.TryParse(prop.Name, out int grupoNum)) continue;
                        if (prop.Value.ValueKind != JsonValueKind.Object) continue;

                        string? mas = prop.Value.TryGetProperty("mas", out var masEl) && masEl.ValueKind == JsonValueKind.String
                            ? masEl.GetString()?.Trim()
                            : null;
                        string? menos = prop.Value.TryGetProperty("menos", out var menosEl) && menosEl.ValueKind == JsonValueKind.String
                            ? menosEl.GetString()?.Trim()
                            : null;

                        respuestasPorGrupo[grupoNum] = (mas, menos);
                    }
                }
            }
            catch
            {
                // Ignorar JSON malformado; quedará marcado como incompleto
            }
        }

        foreach (var grupo in grupos.OrderBy(g => g.Numero))
        {
            respuestasPorGrupo.TryGetValue(grupo.Numero, out var sel);
            var itemMas = BuscarPalabra(grupo, sel.Mas);
            var itemMenos = BuscarPalabra(grupo, sel.Menos);

            string? fMas = itemMas != null
                ? (string.IsNullOrWhiteSpace(itemMas.FactorMas) ? itemMas.Factor : itemMas.FactorMas)
                : null;
            string? fMenos = itemMenos != null
                ? (string.IsNullOrWhiteSpace(itemMenos.FactorMenos) ? itemMenos.Factor : itemMenos.FactorMenos)
                : null;

            bool mismaPalabra = itemMas != null && itemMenos != null &&
                                Normalizar(itemMas.Palabra) == Normalizar(itemMenos.Palabra);
            bool grupoValido = itemMas != null && itemMenos != null && !mismaPalabra;

            if (grupoValido) res.GruposCompletos++;

            if (fMas != null)
            {
                switch (fMas)
                {
                    case "D": res.DMas++; break;
                    case "I": res.IMas++; break;
                    case "S": res.SMas++; break;
                    case "C": res.CMas++; break;
                    case "N": res.NMas++; break;
                }
            }

            if (fMenos != null)
            {
                switch (fMenos)
                {
                    case "D": res.DMenos++; break;
                    case "I": res.IMenos++; break;
                    case "S": res.SMenos++; break;
                    case "C": res.CMenos++; break;
                    case "N": res.NMenos++; break;
                }
            }

            res.DetalleGrupos.Add(new DiscGrupoDetalle
            {
                Grupo = grupo.Numero,
                PalabraMas = itemMas?.Palabra ?? sel.Mas,
                FactorMas = fMas,
                PalabraMenos = itemMenos?.Palabra ?? sel.Menos,
                FactorMenos = fMenos,
                Valido = grupoValido
            });
        }

        bool completo = res.GruposCompletos == grupos.Count && res.TotalMas == grupos.Count && res.TotalMenos == grupos.Count;
        if (!completo)
        {
            res.ValidoParaPerfil = false;
            res.RequiereValidacion = true;
            res.PatronClasico = "Incompleto";
            res.MensajeValidacion = $"Faltan respuestas válidas ({res.GruposCompletos}/{grupos.Count} grupos completos; MÁS={res.TotalMas}/28, MENOS={res.TotalMenos}/28). Se requieren los 28 grupos para determinar el perfil.";
            return res;
        }

        res.ValidoParaPerfil = true;
        (res.SegD, res.RangoSegD) = CalcularSegmentoD(res.DifD);
        (res.SegI, res.RangoSegI) = CalcularSegmentoI(res.DifI);
        (res.SegS, res.RangoSegS) = CalcularSegmentoS(res.DifS);
        (res.SegC, res.RangoSegC) = CalcularSegmentoC(res.DifC);

        res.PatronClasico = DiscPlantillaOficial.ObtenerPatronPorSegmentos(res.SegD, res.SegI, res.SegS, res.SegC);

        if (res.PatronClasico.Equals("Desconcertante", StringComparison.OrdinalIgnoreCase))
        {
            res.RequiereValidacion = true;
            res.MensajeValidacion = "VALIDAR DILIGENCIACIÓN: la combinación de segmentos corresponde al perfil Desconcertante en la plantilla oficial.";
        }
        else if (res.PatronClasico.Equals("Superactivo", StringComparison.OrdinalIgnoreCase) ||
                 res.PatronClasico.Equals("Subactivo", StringComparison.OrdinalIgnoreCase))
        {
            res.RequiereValidacion = true;
            res.MensajeValidacion = $"Perfil especial ({res.PatronClasico}): todos los factores se encuentran en el extremo {(res.PatronClasico == "Superactivo" ? "alto" : "bajo")}; requiere revisión profesional.";
        }
        else
        {
            res.RequiereValidacion = false;
            res.MensajeValidacion = $"Validado contra plantilla oficial Test_DISC (28/28 grupos, MÁS={res.TotalMas}, MENOS={res.TotalMenos}, N+={res.NMas}, N-={res.NMenos}).";
        }

        if (DiscPlantillaOficial.FichasPerfiles.TryGetValue(res.PatronClasico, out var ficha))
        {
            res.FichaPerfil = ficha;
        }

        return res;
    }

    public static string FormatearResumen(DiscResultado res)
    {
        if (!res.ValidoParaPerfil)
            return $"DISC Incompleto ({res.GruposCompletos}/{res.TotalGrupos} grupos válidos)";

        if (res.PatronClasico.Equals("Desconcertante", StringComparison.OrdinalIgnoreCase))
            return $"DISC: VALIDAR DILIGENCIACIÓN (Patrón Desconcertante, Código {res.CodigoSegmento}) | D:{res.DifD:+#;-#;0}({res.SegD}), I:{res.DifI:+#;-#;0}({res.SegI}), S:{res.DifS:+#;-#;0}({res.SegS}), C:{res.DifC:+#;-#;0}({res.SegC})";

        return $"DISC: Patrón del {res.PatronClasico} (Código {res.CodigoSegmento}) | D:{res.DifD:+#;-#;0} (Seg {res.SegD}), I:{res.DifI:+#;-#;0} (Seg {res.SegI}), S:{res.DifS:+#;-#;0} (Seg {res.SegS}), C:{res.DifC:+#;-#;0} (Seg {res.SegC})";
    }

    // Baremos exactos de HOJA DE EVALUACION!T41:W41 en Test_DISC (1).xlsx
    private static (int Seg, string Rango) CalcularSegmentoD(int dif) => dif switch
    {
        >= 9 => (7, ">= +9"),
        >= 5 => (6, "+5 a +8"),
        >= 2 => (5, "+2 a +4"),
        >= 0 => (4, "0 a +1"),
        >= -3 => (3, "-3 a -1"),
        >= -7 => (2, "-7 a -4"),
        _ => (1, "<= -8")
    };

    private static (int Seg, string Rango) CalcularSegmentoI(int dif) => dif switch
    {
        >= 7 => (7, ">= +7"),
        >= 4 => (6, "+4 a +6"),
        >= 2 => (5, "+2 a +3"),
        >= -1 => (4, "-1 a +1"),
        >= -3 => (3, "-3 a -2"),
        >= -7 => (2, "-7 a -4"),
        _ => (1, "<= -8")
    };

    private static (int Seg, string Rango) CalcularSegmentoS(int dif) => dif switch
    {
        >= 8 => (7, ">= +8"),
        >= 3 => (6, "+3 a +7"),
        >= 0 => (5, "0 a +2"),
        >= -3 => (4, "-3 a -1"),
        >= -6 => (3, "-6 a -4"),
        >= -10 => (2, "-10 a -7"),
        _ => (1, "<= -11")
    };

    private static (int Seg, string Rango) CalcularSegmentoC(int dif) => dif switch
    {
        >= 9 => (7, ">= +9"),
        >= 5 => (6, "+5 a +8"),
        >= 3 => (5, "+3 a +4"),
        >= 0 => (4, "0 a +2"),
        >= -2 => (3, "-2 a -1"),
        >= -5 => (2, "-5 a -3"),
        _ => (1, "<= -6")
    };

    private static ItemDiscPalabra? BuscarPalabra(GrupoDisc grupo, string? palabra)
    {
        if (string.IsNullOrWhiteSpace(palabra)) return null;
        string target = Normalizar(palabra);
        return grupo.Palabras.FirstOrDefault(p => Normalizar(p.Palabra) == target);
    }

    private static string Normalizar(string texto)
    {
        string formD = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (char ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
