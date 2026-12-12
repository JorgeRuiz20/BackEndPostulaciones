using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace BackendRRHH.Application.Services;

public static partial class ValidacionEntrada
{
    [GeneratedRegex(@"^\d{8}$")]
    private static partial Regex RegexDni();

    [GeneratedRegex(@"^9\d{8}$")]
    private static partial Regex RegexCelular();

    [GeneratedRegex(@"^[A-Za-z0-9_-]{8,100}$")]
    private static partial Regex RegexToken();

    public static bool EsDniValido([NotNullWhen(true)] string? dni) =>
        !string.IsNullOrWhiteSpace(dni) && RegexDni().IsMatch(dni.Trim());

    public static bool EsCelularValido([NotNullWhen(true)] string? celular) =>
        !string.IsNullOrWhiteSpace(celular) && RegexCelular().IsMatch(celular.Trim());

    public static bool EsTokenValido([NotNullWhen(true)] string? token) =>
        !string.IsNullOrWhiteSpace(token) && RegexToken().IsMatch(token.Trim());

    public static bool EsTextoSeguro([NotNullWhen(true)] string? texto, int minLen, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var t = texto.Trim();
        if (t.Length < minLen || t.Length > maxLen) return false;
        if (t.Contains('<') || t.Contains('>')) return false;
        foreach (var ch in t)
        {
            if (char.IsControl(ch)) return false;
        }
        return true;
    }

    public static bool EsEmailValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var t = email.Trim();
        if (t.Length > 180 || t.Contains('\r') || t.Contains('\n')) return false;
        if (!MailAddress.TryCreate(t, out var addr) || addr.Address != t) return false;
        var atIdx = t.IndexOf('@');
        return atIdx > 0 && t.IndexOf('.', atIdx) > atIdx + 1;
    }
}
