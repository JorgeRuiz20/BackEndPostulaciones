using BackendRRHH.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace BackendRRHH.Application.Services;

public static class ProteccionClaves
{
    private const string Prefijo = "HASH1:";
    private const int BCryptWorkFactor = 12;
    private static readonly PasswordHasher<Postulante> PostulanteHasher = new();
    private static readonly PasswordHasher<UsuarioRRHH> UsuarioHasher = new();

    public static string GenerarTemporal() => Convert.ToHexString(RandomNumberGenerator.GetBytes(12));

    public static string Proteger(Postulante postulante, string clave) => ProtegerBCrypt(clave);

    public static string ProtegerBCrypt(string clave) =>
        BCrypt.Net.BCrypt.EnhancedHashPassword(clave, BCryptWorkFactor);

    public static bool EsBCrypt(string hash) =>
        !string.IsNullOrEmpty(hash) && (hash.StartsWith("$2a$") || hash.StartsWith("$2b$") || hash.StartsWith("$2y$"));

    public static bool EsProtegida(string clave) =>
        EsBCrypt(clave) || clave.StartsWith(Prefijo, StringComparison.Ordinal);

    public static bool Verificar(Postulante postulante, string clave)
    {
        if (EsBCrypt(postulante.Password))
            return BCrypt.Net.BCrypt.EnhancedVerify(clave, postulante.Password);

        if (postulante.Password.StartsWith(Prefijo, StringComparison.Ordinal))
            return PostulanteHasher.VerifyHashedPassword(postulante, postulante.Password[Prefijo.Length..], clave) != PasswordVerificationResult.Failed;

        return CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(postulante.Password),
            System.Text.Encoding.UTF8.GetBytes(clave));
    }

    public static bool VerificarUsuario(UsuarioRRHH usuario, string clave)
    {
        if (EsBCrypt(usuario.Password))
            return BCrypt.Net.BCrypt.EnhancedVerify(clave, usuario.Password);

        return UsuarioHasher.VerifyHashedPassword(usuario, usuario.Password, clave) != PasswordVerificationResult.Failed;
    }
}
