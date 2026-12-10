using System.Text.Json;
using BackendRRHH.Domain.Exceptions;

namespace BackendRRHH.Application.Services;

public static class ValidacionRespuestas
{
    public static void Validar(string? respuestas)
    {
        if (string.IsNullOrWhiteSpace(respuestas)) return;
        if (System.Text.Encoding.UTF8.GetByteCount(respuestas) > 12 * 1024 * 1024)
            throw new DomainException("Las respuestas superan el tamaño permitido.");
        try
        {
            using var doc = JsonDocument.Parse(respuestas);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new DomainException("El formato de las respuestas no es válido.");
        }
        catch (JsonException)
        {
            throw new DomainException("El formato de las respuestas no es válido.");
        }
    }
}
