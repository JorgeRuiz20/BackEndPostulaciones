using System.Text.RegularExpressions;
using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Exceptions;
using BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Application.Services;

public class SolicitudesService : ISolicitudesUseCase
{
    private const int MaxRechazosConsecutivos = 3;
    private const int DiasBloqueoTemporal = 7;

    private readonly EvaluacionesDbContext _db;
    private readonly IRRHHUseCase _rrhhUseCase;
    private readonly IEmailService _emailService;

    public SolicitudesService(
        EvaluacionesDbContext db,
        IRRHHUseCase rrhhUseCase,
        IEmailService emailService)
    {
        _db = db;
        _rrhhUseCase = rrhhUseCase;
        _emailService = emailService;
    }

    public async Task<ValidacionDniResponse> ValidarDniAsync(string dni)
    {
        var limpio = (dni ?? string.Empty).Trim();
        if (!Regex.IsMatch(limpio, @"^\d{8}$"))
        {
            return new ValidacionDniResponse
            {
                Permitido = false,
                Codigo = "INVALIDO",
                Mensaje = "El DNI debe tener exactamente 8 dígitos numéricos."
            };
        }

        var ahora = DateTime.UtcNow;

        var existePostulanteActivo = await _db.Postulantes.AsNoTracking()
            .AnyAsync(p => p.Dni == limpio && p.Modalidad == "Postulante" && p.Activo);
        if (existePostulanteActivo)
        {
            return new ValidacionDniResponse
            {
                Permitido = false,
                Codigo = "EXISTE_ACTIVO",
                Mensaje = "Este DNI ya cuenta con una evaluación registrada en el portal."
            };
        }

        var tienePendienteOAprobada = await _db.SolicitudesPostulacion.AsNoTracking()
            .AnyAsync(s => s.Dni == limpio && (s.Estado == "Pendiente" || s.Estado == "Aprobada"));
        if (tienePendienteOAprobada)
        {
            return new ValidacionDniResponse
            {
                Permitido = false,
                Codigo = "SOLICITUD_PENDIENTE",
                Mensaje = "Este DNI ya tiene una solicitud en revisión o aprobada."
            };
        }

        var ultimoBloqueo = await _db.SolicitudesPostulacion.AsNoTracking()
            .Where(s => s.Dni == limpio && s.Estado == "Rechazada" && s.BloqueoHasta.HasValue && s.BloqueoHasta > ahora)
            .OrderByDescending(s => s.BloqueoHasta)
            .Select(s => s.BloqueoHasta)
            .FirstOrDefaultAsync();

        if (ultimoBloqueo.HasValue)
        {
            var fechaPeru = ultimoBloqueo.Value.AddHours(-5);
            return new ValidacionDniResponse
            {
                Permitido = false,
                Codigo = "BLOQUEADO_TEMPORAL",
                BloqueoHasta = ultimoBloqueo.Value,
                Mensaje = $"Tu DNI presenta una pausa temporal tras {MaxRechazosConsecutivos} solicitudes rechazadas consecutivas. Podrás volver a postular a partir del {fechaPeru:dd/MM/yyyy HH:mm}."
            };
        }

        return new ValidacionDniResponse
        {
            Permitido = true,
            Codigo = "OK",
            Mensaje = "DNI disponible para postular."
        };
    }

    public async Task<SolicitudPostulacionDto> CrearSolicitudPublicaAsync(CrearSolicitudPublicaRequest request)
    {
        // Honeypot anti-bot: los humanos dejan este campo oculto vacío.
        if (!string.IsNullOrWhiteSpace(request.Website))
            throw new DomainException("Solicitud rechazada por validación de seguridad.");

        var dni = (request.Dni ?? string.Empty).Trim();
        var validacion = await ValidarDniAsync(dni);
        if (!validacion.Permitido)
            throw new DomainException(validacion.Mensaje);

        var nombres = (request.Nombres ?? string.Empty).Trim().ToUpperInvariant();
        var apellidos = (request.Apellidos ?? string.Empty).Trim().ToUpperInvariant();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var genero = string.IsNullOrWhiteSpace(request.Genero) ? null : request.Genero.Trim().ToUpperInvariant();
        var area = (request.AreaTrabajo ?? string.Empty).Trim().ToUpperInvariant();
        var puesto = (request.Puesto ?? string.Empty).Trim().ToUpperInvariant();
        var fuente = string.IsNullOrWhiteSpace(request.FuenteReclutamiento)
            ? "PORTAL WEB HIALPESA"
            : request.FuenteReclutamiento.Trim().ToUpperInvariant();
        var tipo = string.Equals(request.TipoPostulante?.Trim(), "Operativo", StringComparison.OrdinalIgnoreCase)
            ? "Operativo"
            : "Administrativo";

        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos))
            throw new DomainException("Ingresa tus nombres y apellidos completos.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            throw new DomainException("Ingresa un correo electrónico válido.");
        if (string.IsNullOrWhiteSpace(area) || string.IsNullOrWhiteSpace(puesto))
            throw new DomainException("Selecciona un área y puesto para postular.");
        if (genero != null && genero != "MASCULINO" && genero != "FEMENINO")
            throw new DomainException("Selecciona un género válido (MASCULINO o FEMENINO).");

        var solicitud = new SolicitudPostulacion
        {
            Id = Guid.NewGuid(),
            Dni = dni,
            Nombres = nombres,
            Apellidos = apellidos,
            Email = email,
            Genero = genero,
            TipoPostulante = tipo,
            AreaTrabajo = area,
            Puesto = puesto,
            FuenteReclutamiento = fuente,
            Estado = "Pendiente",
            FechaSolicitud = DateTime.UtcNow
        };

        _db.SolicitudesPostulacion.Add(solicitud);
        await _db.SaveChangesAsync();

        return MapearDto(solicitud);
    }

    public async Task<List<SolicitudPostulacionDto>> ListarSolicitudesAsync(string? estado = null)
    {
        var query = _db.SolicitudesPostulacion.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(estado) && !string.Equals(estado, "Todos", StringComparison.OrdinalIgnoreCase))
        {
            var est = estado.Trim();
            query = query.Where(s => s.Estado == est);
        }

        var items = await query
            .OrderByDescending(s => s.Estado == "Pendiente")
            .ThenByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.Id)
            .ToListAsync();

        return items.Select(MapearDto).ToList();
    }

    public Task<int> ContarPendientesAsync() =>
        _db.SolicitudesPostulacion.AsNoTracking().CountAsync(s => s.Estado == "Pendiente");

    public async Task<AccionSolicitudResponse> AprobarSolicitudAsync(Guid id, AprobarSolicitudRequest request, Guid? usuarioId, string? usuarioNombre)
    {
        var solicitud = await _db.SolicitudesPostulacion.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new DomainException("La solicitud indicada no existe.");

        if (solicitud.Estado != "Pendiente")
            throw new DomainException($"La solicitud ya fue procesada ({solicitud.Estado}).");

        if (request.Pruebas == null || request.Pruebas.Count == 0)
            throw new DomainException("Selecciona al menos una prueba para aprobar la solicitud.");

        var tipo = request.TipoPostulante?.Trim();
        if (tipo != "Administrativo" && tipo != "Operativo" && tipo != "Personalizado")
            tipo = solicitud.TipoPostulante;

        var crearReq = new CrearPostulanteRequest
        {
            Dni = solicitud.Dni,
            Nombres = solicitud.Nombres,
            Apellidos = solicitud.Apellidos,
            Email = solicitud.Email,
            Genero = solicitud.Genero,
            TipoPostulante = tipo,
            AreaTrabajo = solicitud.AreaTrabajo,
            Puesto = solicitud.Puesto,
            FuenteReclutamiento = solicitud.FuenteReclutamiento,
            Modalidad = "Postulante",
            Encargado = string.IsNullOrWhiteSpace(usuarioNombre) ? "Recursos Humanos" : usuarioNombre.Trim(),
            Pruebas = request.Pruebas,
            EnviarCorreoInmediato = true
        };

        var postulante = await _rrhhUseCase.CrearPostulanteYAsignarAsync(crearReq);

        solicitud.Estado = "Aprobada";
        solicitud.TipoPostulante = tipo;
        solicitud.PostulanteCreadoId = postulante.Id;
        solicitud.RevisadoPorUsuarioId = usuarioId;
        solicitud.RevisadoPorNombre = string.IsNullOrWhiteSpace(usuarioNombre) ? "Recursos Humanos" : usuarioNombre.Trim();
        solicitud.FechaRevision = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var correoOk = string.Equals(postulante.EstadoEnvioCorreo, "Enviado", StringComparison.OrdinalIgnoreCase);
        return new AccionSolicitudResponse
        {
            Exitoso = true,
            CorreoEnviado = correoOk,
            PostulanteCreadoId = postulante.Id,
            Mensaje = correoOk
                ? $"Solicitud aprobada. Se registró a {solicitud.NombreCompleto} y se enviaron las credenciales a {solicitud.Email}."
                : $"Solicitud aprobada y postulante registrado, pero el correo no pudo confirmarse. Puedes reenviarlo desde el módulo Postulantes."
        };
    }

    public async Task<AccionSolicitudResponse> RechazarSolicitudAsync(Guid id, RechazarSolicitudRequest request, Guid? usuarioId, string? usuarioNombre)
    {
        var solicitud = await _db.SolicitudesPostulacion.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new DomainException("La solicitud indicada no existe.");

        if (solicitud.Estado != "Pendiente")
            throw new DomainException($"La solicitud ya fue procesada ({solicitud.Estado}).");

        var motivo = (request.Motivo ?? string.Empty).Trim();
        if (motivo.Length < 5)
            throw new DomainException("Ingresa un motivo claro de rechazo (mínimo 5 caracteres).");
        if (motivo.Length > 600)
            motivo = motivo[..600];

        // Contar rechazos consecutivos recientes para este DNI
        var historial = await _db.SolicitudesPostulacion.AsNoTracking()
            .Where(s => s.Dni == solicitud.Dni && s.Id != solicitud.Id && s.Estado != "Pendiente")
            .OrderByDescending(s => s.FechaRevision ?? s.FechaSolicitud)
            .Take(MaxRechazosConsecutivos)
            .ToListAsync();

        int consecutivosPrevios = 0;
        foreach (var h in historial)
        {
            if (h.Estado == "Rechazada") consecutivosPrevios++;
            else break;
        }

        int totalConsecutivos = consecutivosPrevios + 1;
        DateTime? bloqueoHasta = totalConsecutivos >= MaxRechazosConsecutivos
            ? DateTime.UtcNow.AddDays(DiasBloqueoTemporal)
            : null;

        solicitud.Estado = "Rechazada";
        solicitud.MotivoRechazo = motivo;
        solicitud.RechazosConsecutivos = totalConsecutivos;
        solicitud.BloqueoHasta = bloqueoHasta;
        solicitud.RevisadoPorUsuarioId = usuarioId;
        solicitud.RevisadoPorNombre = string.IsNullOrWhiteSpace(usuarioNombre) ? "Recursos Humanos" : usuarioNombre.Trim();
        solicitud.FechaRevision = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        bool correoEnviado = await _emailService.EnviarRechazoSolicitudAsync(
            solicitud.Email,
            solicitud.NombreCompleto,
            solicitud.Puesto,
            solicitud.AreaTrabajo,
            motivo,
            totalConsecutivos,
            bloqueoHasta
        );

        var mensaje = bloqueoHasta.HasValue
            ? $"Solicitud rechazada (3.º rechazo consecutivo: DNI pausado por {DiasBloqueoTemporal} días). {(correoEnviado ? "Se notificó al postulante por correo." : "No se pudo confirmar el correo.")}"
            : $"Solicitud rechazada. {(correoEnviado ? "Se envió el motivo por correo al postulante." : "No se pudo confirmar el correo.")}";

        return new AccionSolicitudResponse
        {
            Exitoso = true,
            CorreoEnviado = correoEnviado,
            RechazosConsecutivos = totalConsecutivos,
            BloqueoHasta = bloqueoHasta,
            Mensaje = mensaje
        };
    }

    private static SolicitudPostulacionDto MapearDto(SolicitudPostulacion s) => new()
    {
        Id = s.Id,
        Dni = s.Dni,
        Nombres = s.Nombres,
        Apellidos = s.Apellidos,
        NombreCompleto = s.NombreCompleto,
        Email = s.Email,
        Genero = s.Genero,
        TipoPostulante = s.TipoPostulante,
        AreaTrabajo = s.AreaTrabajo,
        Puesto = s.Puesto,
        FuenteReclutamiento = s.FuenteReclutamiento,
        Estado = s.Estado,
        MotivoRechazo = s.MotivoRechazo,
        RechazosConsecutivos = s.RechazosConsecutivos,
        BloqueoHasta = s.BloqueoHasta,
        RevisadoPorNombre = s.RevisadoPorNombre,
        FechaSolicitud = s.FechaSolicitud,
        FechaRevision = s.FechaRevision,
        PostulanteCreadoId = s.PostulanteCreadoId
    };
}
