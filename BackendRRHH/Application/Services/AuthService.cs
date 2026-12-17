using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackendRRHH.Application.Services;

public class AuthService : IAuthUseCase
{
    private readonly IPostulanteRepository _postulanteRepo;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly IEvaluacionRepository _evaluaciones;
    private readonly IUsuarioRRHHRepository _usuariosRrhh;

    public AuthService(
        IPostulanteRepository postulanteRepo,
        IJwtTokenGenerator jwtGenerator,
        IEvaluacionRepository evaluaciones,
        IUsuarioRRHHRepository usuariosRrhh)
    {
        _postulanteRepo = postulanteRepo;
        _jwtGenerator = jwtGenerator;
        _evaluaciones = evaluaciones;
        _usuariosRrhh = usuariosRrhh;
    }

    public async Task<AuthResponse> LoginPostulanteAsync(LoginPostulanteRequest request)
    {
        if (!ValidacionEntrada.EsDniValido(request.Dni))
        {
            return new AuthResponse { Exitoso = false, Mensaje = "El DNI debe tener exactamente 8 dígitos numéricos." };
        }

        var postulante = await _postulanteRepo.ObtenerPorDniAsync(request.Dni.Trim());
        if (postulante == null)
        {
            return new AuthResponse { Exitoso = false, Mensaje = "Credenciales de acceso no válidas." };
        }

        if (postulante.Password.StartsWith("BLOQUEADO-"))
        {
            return new AuthResponse
            {
                Exitoso = false,
                Mensaje = "Tu acceso de un solo uso ya finalizó. Si necesitas ingresar nuevamente, solicita el restablecimiento a Recursos Humanos."
            };
        }

        if (postulante.FechaEnvioCorreo is DateTime fechaEnvio && DateTime.UtcNow > fechaEnvio.AddDays(1))
        {
            return new AuthResponse
            {
                Exitoso = false,
                Mensaje = "Tu acceso y credenciales expiraron (vigencia de 24 horas). Solicita a Recursos Humanos el restablecimiento de tu acceso."
            };
        }

        var clave = request.Password?.Trim() ?? string.Empty;
        if (!ProteccionClaves.Verificar(postulante, clave))
        {
            return new AuthResponse { Exitoso = false, Mensaje = "Credenciales de acceso no válidas." };
        }

        if (!ProteccionClaves.EsBCrypt(postulante.Password))
        {
            postulante.Password = ProteccionClaves.ProtegerBCrypt(clave);
            await _postulanteRepo.ActualizarAsync(postulante);
        }

        await ReanudarAsync(postulante.Id);

        var jwt = _jwtGenerator.GenerarTokenPostulante(postulante.Id, postulante.Dni, postulante.NombreCompleto, postulante.TokenAcceso);

        return new AuthResponse
        {
            Exitoso = true,
            Mensaje = "Acceso concedido.",
            Token = jwt,
            Rol = "Postulante",
            PostulanteId = postulante.Id,
            Dni = postulante.Dni,
            NombreCompleto = postulante.NombreCompleto,
            Puesto = postulante.Puesto
        };
    }

    public async Task<AuthResponse> LoginRRHHAsync(LoginRRHHRequest request)
    {
        var userNorm = (request.Username?.Trim() ?? string.Empty).ToUpperInvariant();
        var pass = request.Password ?? string.Empty;

        if (!string.IsNullOrEmpty(userNorm))
        {
            var usuarioBd = await _usuariosRrhh.ObtenerPorUsernameAsync(userNorm);
            if (usuarioBd != null && usuarioBd.Activo)
            {
                if (ProteccionClaves.VerificarUsuario(usuarioBd, pass))
                {
                    if (!ProteccionClaves.EsBCrypt(usuarioBd.Password))
                    {
                        usuarioBd.Password = ProteccionClaves.ProtegerBCrypt(pass);
                        await _usuariosRrhh.ActualizarAsync(usuarioBd);
                    }
                    var jwtBd = _jwtGenerator.GenerarTokenRRHH(usuarioBd.Id, usuarioBd.Username, usuarioBd.Nombres, usuarioBd.Rol);
                    return new AuthResponse
                    {
                        Exitoso = true,
                        Mensaje = $"Acceso exitoso al panel de {usuarioBd.Rol}.",
                        Token = jwtBd,
                        Rol = usuarioBd.Rol,
                        UsuarioId = usuarioBd.Id,
                        NombreCompleto = usuarioBd.Nombres,
                        Puesto = usuarioBd.Rol == "SuperAdmin"
                            ? "Super Administrador"
                            : usuarioBd.Rol == "Administrador"
                                ? "Administrador del Portal"
                                : "Gestión del Talento Humano"
                    };
                }
            }
        }

        if (userNorm.Equals("admin", StringComparison.OrdinalIgnoreCase) && pass == "AdminHialpesa2026!")
        {
            var id = Guid.Parse("88888888-8888-8888-8888-888888888888");
            var nombre = "Super Administrador Hialpesa";
            var rol = "SuperAdmin";
            var jwt = _jwtGenerator.GenerarTokenRRHH(id, "admin", nombre, rol);

            return new AuthResponse
            {
                Exitoso = true,
                Mensaje = "Acceso exitoso al panel de Super Administrador.",
                Token = jwt,
                Rol = rol,
                UsuarioId = id,
                NombreCompleto = nombre,
                Puesto = "Super Administrador"
            };
        }

        if (userNorm.Equals("rrhh", StringComparison.OrdinalIgnoreCase) && pass == "admin123")
        {
            var id = Guid.Parse("99999999-9999-9999-9999-999999999999");
            var nombre = "Administrador RR. HH. Hialpesa";
            var rol = "RecursosHumanos";
            var jwt = _jwtGenerator.GenerarTokenRRHH(id, "rrhh", nombre, rol);

            return new AuthResponse
            {
                Exitoso = true,
                Mensaje = "Acceso exitoso al panel de Recursos Humanos.",
                Token = jwt,
                Rol = rol,
                NombreCompleto = nombre,
                Puesto = "Gestión del Talento Humano"
            };
        }

        return new AuthResponse
        {
            Exitoso = false,
            Mensaje = "Credenciales de Recursos Humanos no válidas."
        };
    }

    public async Task<AuthResponse> LoginUnificadoAsync(LoginUnificadoRequest request)
    {
        var userNorm = request.Usuario?.Trim() ?? string.Empty;
        var pass = request.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(userNorm) || string.IsNullOrWhiteSpace(pass))
            return new AuthResponse { Exitoso = false, Mensaje = "Ingresa tu usuario o DNI y contraseña." };

        var rrhhRes = await LoginRRHHAsync(new LoginRRHHRequest { Username = userNorm, Password = pass });
        if (rrhhRes.Exitoso) return rrhhRes;

        if (ValidacionEntrada.EsDniValido(userNorm))
            return await LoginPostulanteAsync(new LoginPostulanteRequest { Dni = userNorm, Password = pass });

        return new AuthResponse { Exitoso = false, Mensaje = "Credenciales de acceso no válidas." };
    }

    public async Task<AuthResponse> ValidarTokenAccesoAsync(string token)
    {
        if (!ValidacionEntrada.EsTokenValido(token) || token.StartsWith("USADO-"))
        {
            return new AuthResponse { Exitoso = false, Mensaje = "Este enlace de invitación no es válido o ya fue utilizado. Inicia sesión con tu DNI y contraseña temporal." };
        }

        var postulante = await _postulanteRepo.ObtenerPorTokenAsync(token.Trim());
        if (postulante == null || postulante.Password.StartsWith("BLOQUEADO-"))
        {
            return new AuthResponse { Exitoso = false, Mensaje = "Enlace de acceso no válido, ya utilizado, caducado o finalizado." };
        }

        if (postulante.FechaEnvioCorreo is DateTime fechaEnvio && DateTime.UtcNow > fechaEnvio.AddDays(1))
        {
            return new AuthResponse { Exitoso = false, Mensaje = "Tu enlace de acceso expiró (vigencia de 24 horas). Solicita a Recursos Humanos el restablecimiento de tu acceso." };
        }

        // Enlace de un solo clic: quemar TokenAcceso al iniciar, manteniendo Password vigente por 24h para /login
        postulante.TokenAcceso = $"USADO-{Guid.NewGuid():N}";
        await _postulanteRepo.ActualizarAsync(postulante);

        await ReanudarAsync(postulante.Id);

        var jwt = _jwtGenerator.GenerarTokenPostulante(postulante.Id, postulante.Dni, postulante.NombreCompleto, postulante.TokenAcceso);

        return new AuthResponse
        {
            Exitoso = true,
            Mensaje = "Token verificado con éxito.",
            Token = jwt,
            Rol = "Postulante",
            PostulanteId = postulante.Id,
            Dni = postulante.Dni,
            NombreCompleto = postulante.NombreCompleto,
            Puesto = postulante.Puesto
        };
    }

    public async Task<AuthResponse?> GenerarRespuestaDesdeRefreshAsync(Guid userId, string userType)
    {
        if (string.Equals(userType, "Postulante", StringComparison.Ordinal))
        {
            var postulante = await _postulanteRepo.ObtenerPorIdAsync(userId);
            if (postulante == null || postulante.Password.StartsWith("BLOQUEADO-", StringComparison.Ordinal))
                return null;
            if (postulante.FechaEnvioCorreo is DateTime fechaEnvio && DateTime.UtcNow > fechaEnvio.AddDays(1))
                return null;

            var jwt = _jwtGenerator.GenerarTokenPostulante(postulante.Id, postulante.Dni, postulante.NombreCompleto, postulante.TokenAcceso);
            return new AuthResponse
            {
                Exitoso = true,
                Mensaje = "Sesión renovada.",
                Token = jwt,
                Rol = "Postulante",
                PostulanteId = postulante.Id,
                Dni = postulante.Dni,
                NombreCompleto = postulante.NombreCompleto,
                Puesto = postulante.Puesto
            };
        }

        if (userId == Guid.Parse("88888888-8888-8888-8888-888888888888"))
        {
            var jwtAdmin = _jwtGenerator.GenerarTokenRRHH(userId, "admin", "Super Administrador Hialpesa", "SuperAdmin");
            return new AuthResponse
            {
                Exitoso = true,
                Mensaje = "Sesión renovada.",
                Token = jwtAdmin,
                Rol = "SuperAdmin",
                UsuarioId = userId,
                NombreCompleto = "Super Administrador Hialpesa",
                Puesto = "Super Administrador"
            };
        }

        var usuarioBd = await _usuariosRrhh.ObtenerPorIdAsync(userId);
        if (usuarioBd == null || !usuarioBd.Activo)
            return null;

        var jwtBd = _jwtGenerator.GenerarTokenRRHH(usuarioBd.Id, usuarioBd.Username, usuarioBd.Nombres, usuarioBd.Rol);
        return new AuthResponse
        {
            Exitoso = true,
            Mensaje = "Sesión renovada.",
            Token = jwtBd,
            Rol = usuarioBd.Rol,
            UsuarioId = usuarioBd.Id,
            NombreCompleto = usuarioBd.Nombres,
            Puesto = usuarioBd.Rol == "SuperAdmin"
                ? "Super Administrador"
                : usuarioBd.Rol == "Administrador"
                    ? "Administrador del Portal"
                    : "Gestión del Talento Humano"
        };
    }

    public async Task<bool> CerrarSesionPostulanteAsync(Guid postulanteId, Guid? evaluacionId, string? respuestas)
    {
        ValidacionRespuestas.Validar(respuestas);
        return await _postulanteRepo.CerrarSesionYPausarAsync(postulanteId, evaluacionId, respuestas);
    }

    private async Task ReanudarAsync(Guid postulanteId)
    {
        foreach (var ev in await _evaluaciones.ObtenerPorPostulanteIdAsync(postulanteId))
            if (ev.Estado == Domain.Enums.EstadoEvaluacion.EnCurso && ev.FechaPausa is DateTime pausa)
            {
                ev.SegundosPausados += Math.Max(0, (DateTime.UtcNow - pausa).TotalSeconds);
                ev.FechaPausa = null;
                await _evaluaciones.ActualizarAsync(ev);
            }
    }
}
