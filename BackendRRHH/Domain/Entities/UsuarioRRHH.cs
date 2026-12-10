namespace BackendRRHH.Domain.Entities;

public class UsuarioRRHH
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Rol { get; set; } = "RecursosHumanos";
}
