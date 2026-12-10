using BackendRRHH.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace BackendRRHH.Application.Services;

public static class ProteccionClaves
{
    private const string Prefijo = "HASH1:";
    private static readonly PasswordHasher<Postulante> Hasher = new();

    public static string GenerarTemporal() => Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
    public static string Proteger(Postulante postulante, string clave) => Prefijo + Hasher.HashPassword(postulante, clave);
    public static bool EsProtegida(string clave) => clave.StartsWith(Prefijo, StringComparison.Ordinal);
    public static bool Verificar(Postulante postulante, string clave) => EsProtegida(postulante.Password)
        ? Hasher.VerifyHashedPassword(postulante, postulante.Password[Prefijo.Length..], clave) != PasswordVerificationResult.Failed
        : CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(postulante.Password), System.Text.Encoding.UTF8.GetBytes(clave));
}
