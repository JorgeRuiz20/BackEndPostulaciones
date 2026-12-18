namespace BackendRRHH.Application.DTOs;

public class UsuarioInternoDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Rol { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class CrearUsuarioInternoRequest
{
    public string Username { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Rol { get; set; } = "RecursosHumanos";
    public string? Password { get; set; }
    public bool EnviarCorreoInmediato { get; set; } = true;
}

public class ActualizarUsuarioInternoRequest
{
    public string Nombres { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Rol { get; set; } = "RecursosHumanos";
    public bool Activo { get; set; } = true;
    public string? Password { get; set; }
}

public class ActualizarPostulanteAdminRequest
{
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Puesto { get; set; } = string.Empty;
    public string? AreaTrabajo { get; set; }
    public string? TipoPostulante { get; set; }
    public string? FuenteReclutamiento { get; set; }
    public string? Genero { get; set; }
    public string? CodigoTrabajador { get; set; }
    public string? MotivoCambio { get; set; }
    public string? AreaDestino { get; set; }
    public string? PuestoDestino { get; set; }
}
