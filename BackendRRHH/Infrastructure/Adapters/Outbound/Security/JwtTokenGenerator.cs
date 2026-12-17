using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BackendRRHH.Application.Ports.Outbound;
using Microsoft.IdentityModel.Tokens;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Security;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _config;

    public JwtTokenGenerator(IConfiguration config)
    {
        _config = config;
    }

    public string GenerarTokenPostulante(Guid postulanteId, string dni, string nombreCompleto, string tokenAcceso)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, postulanteId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, "Postulante"),
            new("postulanteId", postulanteId.ToString()),
            new("versionAcceso", HuellaAcceso(tokenAcceso)),
            new("dni", dni),
            new(ClaimTypes.Name, nombreCompleto)
        };

        return GenerarJwt(claims);
    }

    public static string HuellaAcceso(string tokenAcceso) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(tokenAcceso)));

    public string GenerarTokenRRHH(Guid usuarioId, string username, string nombreCompleto, string rol)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, rol),
            new("username", username),
            new(ClaimTypes.Name, nombreCompleto)
        };

        return GenerarJwt(claims);
    }

    private string GenerarJwt(IEnumerable<Claim> claims)
    {
        var keyString = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key no configurada.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expires = int.TryParse(_config["Jwt:ExpireMinutes"], out var mins) && mins > 0
            ? DateTime.UtcNow.AddMinutes(mins)
            : DateTime.UtcNow.AddHours(int.TryParse(_config["Jwt:ExpireHours"], out var h) ? h : 4);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
