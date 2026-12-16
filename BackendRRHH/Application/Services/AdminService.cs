using System.Security.Cryptography;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace BackendRRHH.Application.Services;

public class AdminService : IAdminUseCase
{
    private const string EnlacePortalLogin = "https://jorgeruiz20.github.io/FrontEndPostulaciones/#/login";
    private static readonly HashSet<string> RolesPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "RecursosHumanos",
        "Administrador",
        "SuperAdmin"
    };

    private static bool EsSuperAdmin(string? rol) =>
        string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

    private static bool EsRolPrivilegiado(string? rol) =>
        string.Equals(rol, "Administrador", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

    private readonly IUsuarioRRHHRepository _usuariosRepo;
    private readonly IPostulanteRepository _postulanteRepo;
    private readonly IEmailService _emailService;
    private readonly ICatalogoAreasPuestosRepository? _areasPuestosRepo;

    public AdminService(
        IUsuarioRRHHRepository usuariosRepo,
        IPostulanteRepository postulanteRepo,
        IEmailService emailService,
        ICatalogoAreasPuestosRepository? areasPuestosRepo = null)
    {
        _usuariosRepo = usuariosRepo;
        _postulanteRepo = postulanteRepo;
        _emailService = emailService;
        _areasPuestosRepo = areasPuestosRepo;
    }

    public async Task<List<UsuarioInternoDto>> ObtenerUsuariosInternosAsync()
    {
        var lista = await _usuariosRepo.ObtenerTodosAsync();
        return lista.Select(Mapear).ToList();
    }

    public async Task<(UsuarioInternoDto Usuario, string ClaveGenerada, bool CorreoEnviado)> CrearUsuarioInternoAsync(CrearUsuarioInternoRequest request, string rolSolicitante)
    {
        if (!ValidacionEntrada.EsTextoSeguro(request.Username, 3, 60) || request.Username.Contains(' '))
            throw new DomainException("El nombre de usuario debe tener entre 3 y 60 caracteres sin espacios.");
        if (!ValidacionEntrada.EsTextoSeguro(request.Nombres, 2, 150))
            throw new DomainException("El nombre completo no es válido.");
        if (!string.IsNullOrWhiteSpace(request.Email) && !ValidacionEntrada.EsEmailValido(request.Email))
            throw new DomainException("El correo electrónico no es válido.");

        var rolNormalizado = NormalizarRol(request.Rol);
        if (!EsSuperAdmin(rolSolicitante) && EsRolPrivilegiado(rolNormalizado))
            throw new DomainException("Solo el Super Administrador puede crear cuentas de Administrador o Super Administrador.");
        if (string.Equals(request.Username.Trim(), "admin", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("El nombre de usuario 'admin' está reservado para el Super Administrador del sistema.");
        var existente = await _usuariosRepo.ObtenerPorUsernameAsync(request.Username.Trim());
        if (existente != null)
            throw new DomainException($"Ya existe un usuario con el nombre '{request.Username.Trim()}'.");

        var clave = string.IsNullOrWhiteSpace(request.Password) ? GenerarClaveSegura() : request.Password.Trim();
        if (clave.Length < 6)
            throw new DomainException("La contraseña debe tener al menos 6 caracteres.");

        var usuario = new UsuarioRRHH
        {
            Username = request.Username.Trim().ToLowerInvariant(),
            Nombres = request.Nombres.Trim().ToUpperInvariant(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant(),
            Rol = rolNormalizado,
            Activo = true
        };
        var hasher = new PasswordHasher<UsuarioRRHH>();
        usuario.Password = hasher.HashPassword(usuario, clave);

        await _usuariosRepo.CrearAsync(usuario);

        bool correoEnviado = false;
        if (request.EnviarCorreoInmediato && !string.IsNullOrWhiteSpace(usuario.Email))
        {
            correoEnviado = await _emailService.EnviarAccesoUsuarioInternoAsync(
                usuario.Email,
                usuario.Nombres,
                usuario.Username,
                clave,
                usuario.Rol,
                EnlacePortalLogin);
        }

        return (Mapear(usuario), clave, correoEnviado);
    }

    public async Task<UsuarioInternoDto> ActualizarUsuarioInternoAsync(Guid id, ActualizarUsuarioInternoRequest request, string rolSolicitante, Guid? solicitanteId)
    {
        var usuario = await _usuariosRepo.ObtenerPorIdAsync(id)
            ?? throw new DomainException("Usuario interno no encontrado.");

        if (!EsSuperAdmin(rolSolicitante) && EsRolPrivilegiado(usuario.Rol))
            throw new DomainException("Solo el Super Administrador puede editar cuentas de Administrador.");

        var rolDestino = NormalizarRol(request.Rol);
        if (!EsSuperAdmin(rolSolicitante) && EsRolPrivilegiado(rolDestino))
            throw new DomainException("Solo el Super Administrador puede asignar el rol de Administrador.");

        if (solicitanteId.HasValue && solicitanteId.Value == id && (!request.Activo || !string.Equals(rolDestino, usuario.Rol, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("No puedes desactivar o cambiar el rol de tu propia cuenta mientras tienes la sesión iniciada.");

        if (!ValidacionEntrada.EsTextoSeguro(request.Nombres, 2, 150))
            throw new DomainException("El nombre completo no es válido.");
        if (!string.IsNullOrWhiteSpace(request.Email) && !ValidacionEntrada.EsEmailValido(request.Email))
            throw new DomainException("El correo electrónico no es válido.");

        usuario.Nombres = request.Nombres.Trim().ToUpperInvariant();
        usuario.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        usuario.Rol = rolDestino;
        usuario.Activo = request.Activo;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            if (request.Password.Trim().Length < 6)
                throw new DomainException("La contraseña debe tener al menos 6 caracteres.");
            var hasher = new PasswordHasher<UsuarioRRHH>();
            usuario.Password = hasher.HashPassword(usuario, request.Password.Trim());
        }

        await _usuariosRepo.ActualizarAsync(usuario);
        return Mapear(usuario);
    }

    public async Task EliminarUsuarioInternoAsync(Guid id, Guid? solicitanteId, string rolSolicitante)
    {
        if (solicitanteId.HasValue && solicitanteId.Value == id)
            throw new DomainException("No puedes eliminar tu propio usuario mientras tienes la sesión iniciada.");

        var usuario = await _usuariosRepo.ObtenerPorIdAsync(id)
            ?? throw new DomainException("Usuario interno no encontrado.");

        if (!EsSuperAdmin(rolSolicitante) && EsRolPrivilegiado(usuario.Rol))
            throw new DomainException("Solo el Super Administrador puede eliminar cuentas de Administrador.");

        await _usuariosRepo.EliminarAsync(usuario.Id);
    }

    public async Task<(string NuevaPassword, bool CorreoEnviado)> RestablecerUsuarioInternoAsync(Guid id, bool enviarCorreo, string rolSolicitante)
    {
        var usuario = await _usuariosRepo.ObtenerPorIdAsync(id)
            ?? throw new DomainException("Usuario interno no encontrado.");

        if (!EsSuperAdmin(rolSolicitante) && EsRolPrivilegiado(usuario.Rol))
            throw new DomainException("Solo el Super Administrador puede restablecer credenciales de un Administrador.");

        var nuevaClave = GenerarClaveSegura();
        var hasher = new PasswordHasher<UsuarioRRHH>();
        usuario.Password = hasher.HashPassword(usuario, nuevaClave);
        await _usuariosRepo.ActualizarAsync(usuario);

        bool correoEnviado = false;
        if (enviarCorreo && !string.IsNullOrWhiteSpace(usuario.Email))
        {
            correoEnviado = await _emailService.EnviarAccesoUsuarioInternoAsync(
                usuario.Email,
                usuario.Nombres,
                usuario.Username,
                nuevaClave,
                usuario.Rol,
                EnlacePortalLogin);
        }

        return (nuevaClave, correoEnviado);
    }

    public async Task<PostulanteResumenDto> ActualizarPostulanteAsync(Guid id, ActualizarPostulanteAdminRequest request)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(id)
            ?? throw new DomainException("Postulante no encontrado.");

        if (!ValidacionEntrada.EsDniValido(request.Dni))
            throw new DomainException("El DNI debe tener exactamente 8 dígitos numéricos.");
        if (!ValidacionEntrada.EsTextoSeguro(request.Nombres, 2, 120) ||
            !ValidacionEntrada.EsTextoSeguro(request.Apellidos, 2, 120) ||
            !ValidacionEntrada.EsTextoSeguro(request.Puesto, 2, 150))
            throw new DomainException("Nombres, apellidos y puesto no son válidos.");
        if (!ValidacionEntrada.EsEmailValido(request.Email))
            throw new DomainException("El correo electrónico no es válido.");
        if (!string.IsNullOrWhiteSpace(request.AreaTrabajo) && !ValidacionEntrada.EsTextoSeguro(request.AreaTrabajo, 2, 150))
            throw new DomainException("El área de trabajo no es válida.");
        if (!string.IsNullOrWhiteSpace(request.CodigoTrabajador) && !ValidacionEntrada.EsTextoSeguro(request.CodigoTrabajador, 2, 40))
            throw new DomainException("El código del trabajador no es válido.");
        if (string.Equals(postulante.Modalidad, "CambioPuesto", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.CodigoTrabajador))
            throw new DomainException("El código del trabajador es obligatorio para Cambio de Puesto.");
        if (!string.IsNullOrWhiteSpace(request.AreaDestino) && !ValidacionEntrada.EsTextoSeguro(request.AreaDestino, 2, 150))
            throw new DomainException("El área destino no es válida.");
        if (!string.IsNullOrWhiteSpace(request.PuestoDestino) && !ValidacionEntrada.EsTextoSeguro(request.PuestoDestino, 2, 150))
            throw new DomainException("El puesto destino no es válido.");

        var modalidad = string.IsNullOrWhiteSpace(postulante.Modalidad) ? "Postulante" : postulante.Modalidad;
        var dniNuevo = request.Dni.Trim();
        if (!string.Equals(postulante.Dni, dniNuevo, StringComparison.Ordinal))
        {
            var otro = await _postulanteRepo.ObtenerPorDniYModalidadAsync(dniNuevo, modalidad);
            if (otro != null && otro.Id != postulante.Id)
                throw new DomainException($"Ya existe otro registro activo en {(modalidad == "CambioPuesto" ? "Cambio de Puesto" : "Postulantes")} con el DNI {dniNuevo}.");
        }

        postulante.Dni = dniNuevo;
        postulante.Nombres = request.Nombres.Trim().ToUpperInvariant();
        postulante.Apellidos = request.Apellidos.Trim().ToUpperInvariant();
        postulante.Email = request.Email.Trim().ToLowerInvariant();
        postulante.Puesto = request.Puesto.Trim().ToUpperInvariant();
        postulante.AreaTrabajo = string.IsNullOrWhiteSpace(request.AreaTrabajo) ? null : request.AreaTrabajo.Trim().ToUpperInvariant();
        postulante.TipoPostulante = string.IsNullOrWhiteSpace(request.TipoPostulante) ? postulante.TipoPostulante : request.TipoPostulante.Trim();
        postulante.FuenteReclutamiento = string.IsNullOrWhiteSpace(request.FuenteReclutamiento) ? postulante.FuenteReclutamiento : request.FuenteReclutamiento.Trim().ToUpperInvariant();

        if (string.Equals(modalidad, "CambioPuesto", StringComparison.OrdinalIgnoreCase))
        {
            postulante.CambioPuesto ??= new Domain.Entities.CambioPuesto { PostulanteId = postulante.Id, FechaRegistro = postulante.FechaCreacion };
            postulante.CambioPuesto.AreaActual = postulante.AreaTrabajo;
            postulante.CambioPuesto.PuestoActual = postulante.Puesto;
            if (!string.IsNullOrWhiteSpace(request.CodigoTrabajador))
                postulante.CambioPuesto.CodigoTrabajador = request.CodigoTrabajador.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(request.MotivoCambio))
                postulante.CambioPuesto.Motivo = request.MotivoCambio.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(request.AreaDestino))
                postulante.CambioPuesto.AreaDestino = request.AreaDestino.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(request.PuestoDestino))
                postulante.CambioPuesto.PuestoDestino = request.PuestoDestino.Trim().ToUpperInvariant();
        }

        await _postulanteRepo.ActualizarAsync(postulante);
        if (_areasPuestosRepo != null)
        {
            await _areasPuestosRepo.RegistrarSiNoExisteAsync(postulante.AreaTrabajo, postulante.Puesto);
            if (postulante.CambioPuesto != null)
                await _areasPuestosRepo.RegistrarSiNoExisteAsync(postulante.CambioPuesto.AreaDestino, postulante.CambioPuesto.PuestoDestino);
        }

        return new PostulanteResumenDto
        {
            Id = postulante.Id,
            Dni = postulante.Dni,
            NombreCompleto = postulante.NombreCompleto,
            Email = postulante.Email,
            Puesto = postulante.Puesto,
            AreaTrabajo = postulante.AreaTrabajo,
            TipoPostulante = postulante.TipoPostulante,
            FuenteReclutamiento = postulante.FuenteReclutamiento,
            ProcesoId = postulante.ProcesoId,
            Encargado = postulante.Encargado ?? "Administrador RR. HH.",
            Modalidad = modalidad,
            CodigoTrabajador = postulante.CambioPuesto?.CodigoTrabajador,
            MotivoCambio = postulante.CambioPuesto?.Motivo,
            AreaDestino = postulante.CambioPuesto?.AreaDestino,
            PuestoDestino = postulante.CambioPuesto?.PuestoDestino,
            TokenAcceso = postulante.TokenAcceso,
            FechaEnvioCorreo = postulante.FechaEnvioCorreo,
            EstadoEnvioCorreo = postulante.EstadoEnvioCorreo,
            FechaCreacion = postulante.FechaCreacion
        };
    }

    public async Task EliminarPostulanteAsync(Guid id)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(id)
            ?? throw new DomainException("Postulante no encontrado.");
        await _postulanteRepo.EliminarAsync(postulante.Id);
    }

    private static string NormalizarRol(string? rol)
    {
        var r = rol?.Trim() ?? string.Empty;
        if (!RolesPermitidos.Contains(r))
            throw new DomainException("El rol debe ser 'RecursosHumanos', 'Administrador' o 'SuperAdmin'.");
        if (r.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)) return "SuperAdmin";
        return r.Equals("Administrador", StringComparison.OrdinalIgnoreCase) ? "Administrador" : "RecursosHumanos";
    }

    private static string GenerarClaveSegura()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";
        var bytes = RandomNumberGenerator.GetBytes(10);
        var buf = new char[10];
        for (int i = 0; i < buf.Length; i++)
            buf[i] = chars[bytes[i] % chars.Length];
        return new string(buf);
    }

    private static UsuarioInternoDto Mapear(UsuarioRRHH u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Nombres = u.Nombres,
        Email = u.Email,
        Rol = u.Rol,
        Activo = u.Activo
    };
}
