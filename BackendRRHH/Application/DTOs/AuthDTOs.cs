namespace BackendRRHH.Application.DTOs;

public class LoginPostulanteRequest
{
    public string Dni { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginRRHHRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginUnificadoRequest
{
    public string Usuario { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public bool Exitoso { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public Guid? PostulanteId { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
}
