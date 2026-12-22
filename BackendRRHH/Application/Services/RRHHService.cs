using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Enums;
using BackendRRHH.Domain.Exceptions;
using BackendRRHH.Domain.Services;

namespace BackendRRHH.Application.Services;

public class RRHHService : IRRHHUseCase
{
    private readonly IPostulanteRepository _postulanteRepo;
    private readonly IEvaluacionRepository _evaluacionRepo;
    private readonly ICatalogoPruebasRepository _catalogoRepo;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ICatalogoAreasPuestosRepository? _areasPuestosRepo;

    public RRHHService(
        IPostulanteRepository postulanteRepo,
        IEvaluacionRepository evaluacionRepo,
        ICatalogoPruebasRepository catalogoRepo,
        IEmailService emailService,
        IConfiguration configuration,
        ICatalogoAreasPuestosRepository? areasPuestosRepo = null)
    {
        _postulanteRepo = postulanteRepo;
        _evaluacionRepo = evaluacionRepo;
        _catalogoRepo = catalogoRepo;
        _emailService = emailService;
        _configuration = configuration;
        _areasPuestosRepo = areasPuestosRepo;
    }

    public async Task<List<PostulanteResumenDto>> ObtenerPostulantesAsync(string? busqueda = null, string? estado = null)
    {
        var postulantes = await _postulanteRepo.ObtenerTodosAsync();
        var evaluacionesPorPostulante = (await _evaluacionRepo.ObtenerTodasAsync()).ToLookup(e => e.PostulanteId);
        var nombresCv = await _postulanteRepo.ObtenerNombresCvAsync();
        var lista = new List<PostulanteResumenDto>();

        foreach (var p in postulantes)
        {
            var evs = evaluacionesPorPostulante[p.Id].ToList();
            int total = evs.Count;
            int completadas = evs.Count(e => e.Estado == EstadoEvaluacion.Completado);
            int enCurso = evs.Count(e => e.Estado == EstadoEvaluacion.EnCurso);
            int pendientes = evs.Count(e => e.Estado == EstadoEvaluacion.Pendiente);

            string estadoGeneral = "No iniciado";
            bool accesoBloqueado = p.Password.StartsWith("BLOQUEADO-", StringComparison.Ordinal);
            bool accesoVencido = DateTime.UtcNow >= (p.FechaEnvioCorreo ?? p.FechaCreacion).AddDays(1);
            if (total > 0 && completadas == total)
                estadoGeneral = "Completado";
            else if (total > 0 && accesoVencido)
                estadoGeneral = "Abandono";
            else if (accesoBloqueado)
                estadoGeneral = "Bloqueado";
            else if (enCurso > 0 || completadas > 0)
                estadoGeneral = "En proceso";

            var dto = new PostulanteResumenDto
            {
                TipoPostulante = p.TipoPostulante, AreaTrabajo = p.AreaTrabajo, FuenteReclutamiento = p.FuenteReclutamiento,
                Genero = p.Genero,
                FechaNacimiento = p.FechaNacimiento, FormacionAcademica = p.FormacionAcademica, Especialidad = p.Especialidad,
                Celular = p.Celular, Encargado = p.Encargado ?? "Administrador RR. HH.",
                Modalidad = string.IsNullOrWhiteSpace(p.Modalidad) ? "Postulante" : p.Modalidad,
                CodigoTrabajador = p.CambioPuesto?.CodigoTrabajador,
                MotivoCambio = p.CambioPuesto?.Motivo,
                AreaDestino = p.CambioPuesto?.AreaDestino,
                PuestoDestino = p.CambioPuesto?.PuestoDestino,
                FechaInicioEvaluacion = evs.Where(e => e.FechaInicio.HasValue).Select(e => e.FechaInicio).OrderBy(f => f).FirstOrDefault(),
                Id = p.Id,
                Dni = p.Dni,
                NombreCompleto = p.NombreCompleto,
                Email = p.Email,
                Puesto = p.Puesto,
                ProcesoId = p.ProcesoId,
                EstadoGeneral = estadoGeneral,
                PruebasPendientes = pendientes,
                PruebasEnCurso = enCurso,
                PruebasCompletadas = completadas,
                TotalPruebas = total,
                FechaEnvioCorreo = p.FechaEnvioCorreo,
                EstadoEnvioCorreo = p.EstadoEnvioCorreo,
                FechaCreacion = p.FechaCreacion,
                TieneCv = nombresCv.ContainsKey(p.Id),
                NombreArchivoCv = nombresCv.TryGetValue(p.Id, out var nombreCv) ? nombreCv : null
            };

            lista.Add(dto);
        }

        // Filtro por búsqueda
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var q = busqueda.Trim().ToLower();
            lista = lista.Where(p =>
                p.Dni.ToLower().Contains(q) ||
                p.NombreCompleto.ToLower().Contains(q) ||
                p.Puesto.ToLower().Contains(q) ||
                p.Email.ToLower().Contains(q)
            ).ToList();
        }

        // Filtro por estado
        if (!string.IsNullOrWhiteSpace(estado) && estado != "Todos")
        {
            lista = lista.Where(p => p.EstadoGeneral.Equals(estado.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return lista
            .OrderByDescending(p => p.FechaEnvioCorreo ?? p.FechaCreacion)
            .ThenByDescending(p => p.FechaCreacion)
            .ThenByDescending(p => p.Id)
            .ToList();
    }

    public async Task<DetallePostulanteDto?> ObtenerDetallePostulanteAsync(Guid postulanteId)
    {
        var p = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (p == null) return null;

        var evs = (await _evaluacionRepo.ObtenerPorPostulanteIdAsync(postulanteId))
            .OrderBy(e => OrdenPrueba(e.TipoPrueba))
            .ThenBy(e => e.FechaAsignacion)
            .ThenBy(e => e.Id)
            .ToList();
        var (gruposDisc, itemsIc, itemsAnalogias, itemsComprension) = await ObtenerCriteriosCatalogoAsync();
        var cv = await _postulanteRepo.ObtenerCvPorPostulanteIdAsync(postulanteId);

        return new DetallePostulanteDto
        {
            TipoPostulante = p.TipoPostulante, AreaTrabajo = p.AreaTrabajo, FuenteReclutamiento = p.FuenteReclutamiento,
            Genero = p.Genero,
            FechaNacimiento = p.FechaNacimiento, FormacionAcademica = p.FormacionAcademica, Especialidad = p.Especialidad,
            Celular = p.Celular,
            Modalidad = string.IsNullOrWhiteSpace(p.Modalidad) ? "Postulante" : p.Modalidad,
            CodigoTrabajador = p.CambioPuesto?.CodigoTrabajador,
            MotivoCambio = p.CambioPuesto?.Motivo,
            AreaDestino = p.CambioPuesto?.AreaDestino,
            PuestoDestino = p.CambioPuesto?.PuestoDestino,
            Id = p.Id,
            Dni = p.Dni,
            Nombres = p.Nombres,
            Apellidos = p.Apellidos,
            Email = p.Email,
            Puesto = p.Puesto,
            ProcesoId = p.ProcesoId,
            AccesoBloqueado = p.Password.StartsWith("BLOQUEADO-", StringComparison.Ordinal)
                || (p.FechaEnvioCorreo is DateTime fEnv && DateTime.UtcNow > fEnv.AddDays(1)),
            FechaEnvioCorreo = p.FechaEnvioCorreo,
            TieneCv = cv != null,
            NombreArchivoCv = cv?.NombreArchivo,
            Evaluaciones = evs.Select(e =>
            {
                var (discRes, icRes, waisRes, resumenCalculado, puntajeCalculado) = CalcularAnalisisEvaluacion(e, gruposDisc, itemsIc, itemsAnalogias, itemsComprension);
                return new DetalleEvaluacionPostulanteDto
                {
                    Id = e.Id,
                    CodigoPrueba = e.CodigoPrueba,
                    TituloPrueba = e.TituloPrueba,
                    TipoPrueba = e.TipoPrueba,
                    Estado = e.Estado,
                    MinutosDuracion = e.MinutosDuracion,
                    MinutosUtilizados = e.MinutosUtilizados,
                    FechaInicio = e.FechaInicio,
                    FechaFin = e.FechaFin,
                    CondicionCierre = e.CondicionFin,
                    RespuestasJson = e.RespuestasJson,
                    ResultadoResumen = resumenCalculado ?? e.ResultadoResumen,
                    PuntajeTotal = puntajeCalculado ?? e.PuntajeTotal,
                    AnalisisDisc = discRes,
                    AnalisisDominos = e.TipoPrueba == TipoPrueba.DominosTIG && e.CodigoPrueba == "DOMINOS-TIG2" && e.Estado == EstadoEvaluacion.Completado ? DominosCalculator.Calcular(e.RespuestasJson) : null,
                    AnalisisInstrucciones = icRes,
                    AnalisisWais = waisRes
                };
            }).ToList()
        };
    }

    public async Task<PostulanteResumenDto> CrearPostulanteYAsignarAsync(CrearPostulanteRequest request)
    {
        if (!ValidacionEntrada.EsDniValido(request.Dni))
            throw new DomainException("El DNI del postulante debe tener exactamente 8 dígitos numéricos.");

        var modalidad = string.Equals(request.Modalidad?.Trim(), "CambioPuesto", StringComparison.OrdinalIgnoreCase)
            ? "CambioPuesto"
            : "Postulante";

        var existente = await _postulanteRepo.ObtenerPorDniYModalidadAsync(request.Dni.Trim(), modalidad);
        if (existente != null)
            throw new DomainException($"Ya existe un registro activo en {(modalidad == "CambioPuesto" ? "Cambio de Puesto" : "Postulantes")} con el DNI {request.Dni}.");

        if (!ValidacionEntrada.EsTextoSeguro(request.Nombres, 2, 120) ||
            !ValidacionEntrada.EsTextoSeguro(request.Apellidos, 2, 120) ||
            !ValidacionEntrada.EsTextoSeguro(request.Puesto, 2, 150))
            throw new DomainException("Nombres, apellidos y puesto deben ser válidos y no contener caracteres no permitidos.");

        if (!string.IsNullOrWhiteSpace(request.AreaTrabajo) && !ValidacionEntrada.EsTextoSeguro(request.AreaTrabajo, 2, 150))
            throw new DomainException("El área de trabajo no es válida.");
        if (!string.IsNullOrWhiteSpace(request.FuenteReclutamiento) && !ValidacionEntrada.EsTextoSeguro(request.FuenteReclutamiento, 2, 80))
            throw new DomainException("La fuente de reclutamiento no es válida.");
        if (!string.IsNullOrWhiteSpace(request.TipoPostulante) && !ValidacionEntrada.EsTextoSeguro(request.TipoPostulante, 2, 30))
            throw new DomainException("El tipo de postulante no es válido.");
        if (!string.IsNullOrWhiteSpace(request.ProcesoId) && !ValidacionEntrada.EsTextoSeguro(request.ProcesoId, 2, 80))
            throw new DomainException("El identificador de proceso no es válido.");
        if (request.FechaNacimiento.HasValue &&
            (request.FechaNacimiento.Value > DateTime.UtcNow.AddYears(-16) || request.FechaNacimiento.Value < DateTime.UtcNow.AddYears(-100)))
            throw new DomainException("La fecha de nacimiento ingresada no es válida.");
        if (!ValidacionEntrada.EsEmailValido(request.Email))
            throw new DomainException("El correo electrónico no es válido.");

        var catalogo = await _catalogoRepo.ObtenerTodasAsync();
        if (request.Pruebas != null && request.Pruebas.Count > 0)
        {
            if (request.Pruebas.Any(p => p == null || string.IsNullOrWhiteSpace(p.CodigoPrueba) || p.MinutosDuracion < 1 || p.MinutosDuracion > 120))
                throw new DomainException("Cada prueba debe tener un código válido y una duración entre 1 y 120 minutos.");
            if (request.Pruebas.Select(p => p.CodigoPrueba.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != request.Pruebas.Count)
                throw new DomainException("No se puede seleccionar una prueba más de una vez.");
            if (request.Pruebas.Any(p => !catalogo.Any(c => c.Codigo.Equals(p.CodigoPrueba.Trim(), StringComparison.OrdinalIgnoreCase))))
                throw new DomainException("Una de las pruebas seleccionadas no existe en el catálogo.");
        }

        if (modalidad == "CambioPuesto" && !ValidacionEntrada.EsTextoSeguro(request.CodigoTrabajador, 2, 40))
            throw new DomainException("El código del trabajador es obligatorio (entre 2 y 40 caracteres válidos) para Trabajadores.");
        if (!string.IsNullOrWhiteSpace(request.CodigoTrabajador) && !ValidacionEntrada.EsTextoSeguro(request.CodigoTrabajador, 2, 40))
            throw new DomainException("El código del trabajador no es válido.");

        var motivoCambio = string.IsNullOrWhiteSpace(request.MotivoCambio)
            ? "Cambio de Puesto"
            : request.MotivoCambio.Trim();
        if (modalidad == "CambioPuesto" && !ValidacionEntrada.EsTextoSeguro(motivoCambio, 2, 100))
            throw new DomainException("El motivo del movimiento debe ser válido (entre 2 y 100 caracteres).");

        var areaDestFinal = string.IsNullOrWhiteSpace(request.AreaDestino) ? request.AreaTrabajo?.Trim() : request.AreaDestino.Trim();
        var puestoDestFinal = string.IsNullOrWhiteSpace(request.PuestoDestino) ? request.Puesto.Trim() : request.PuestoDestino.Trim();

        if (modalidad == "CambioPuesto")
        {
            if (motivoCambio.Equals("Cambio de Puesto", StringComparison.OrdinalIgnoreCase) &&
                (!ValidacionEntrada.EsTextoSeguro(areaDestFinal, 2, 150) || !ValidacionEntrada.EsTextoSeguro(request.PuestoDestino, 2, 150)))
                throw new DomainException("La nueva área y el nuevo puesto al que postula son obligatorios para Cambio de Puesto.");
            if (motivoCambio.Equals("Cambio de Área", StringComparison.OrdinalIgnoreCase) &&
                (!ValidacionEntrada.EsTextoSeguro(request.AreaDestino, 2, 150) || !ValidacionEntrada.EsTextoSeguro(request.PuestoDestino, 2, 150)))
                throw new DomainException("La nueva área y el nuevo puesto al que postula son obligatorios para Cambio de Área.");
        }
        if (!string.IsNullOrWhiteSpace(request.AreaDestino) && !ValidacionEntrada.EsTextoSeguro(request.AreaDestino, 2, 150))
            throw new DomainException("El área destino no es válida.");
        if (!string.IsNullOrWhiteSpace(request.PuestoDestino) && !ValidacionEntrada.EsTextoSeguro(request.PuestoDestino, 2, 150))
            throw new DomainException("El puesto destino no es válido.");

        var claveTemporal = request.Dni.Trim();
        var postulante = new Postulante
        {
            TipoPostulante = request.TipoPostulante?.Trim(),
            AreaTrabajo = request.AreaTrabajo?.Trim().ToUpperInvariant(),
            FuenteReclutamiento = modalidad == "CambioPuesto"
                ? motivoCambio.ToUpperInvariant()
                : request.FuenteReclutamiento?.Trim().ToUpperInvariant(),
            Modalidad = modalidad,
            Genero = string.IsNullOrWhiteSpace(request.Genero) ? null : request.Genero.Trim().ToUpperInvariant(),
            FechaNacimiento = request.FechaNacimiento,
            FormacionAcademica = request.FormacionAcademica?.Trim().ToUpperInvariant(),
            Especialidad = request.Especialidad?.Trim().ToUpperInvariant(),
            Encargado = (request.Encargado?.Trim() ?? "Administrador RR. HH.").ToUpperInvariant(),
            Dni = request.Dni.Trim(),
            Nombres = request.Nombres.Trim().ToUpperInvariant(),
            Apellidos = request.Apellidos.Trim().ToUpperInvariant(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Puesto = request.Puesto.Trim().ToUpperInvariant(),
            ProcesoId = string.IsNullOrWhiteSpace(request.ProcesoId) ? "PROC-2026-01" : request.ProcesoId.Trim().ToUpperInvariant(),
            FechaCreacion = DateTime.UtcNow
        };

        if (modalidad == "CambioPuesto")
        {
            postulante.CambioPuesto = new CambioPuesto
            {
                PostulanteId = postulante.Id,
                CodigoTrabajador = request.CodigoTrabajador!.Trim().ToUpperInvariant(),
                Motivo = motivoCambio.ToUpperInvariant(),
                AreaActual = postulante.AreaTrabajo,
                PuestoActual = postulante.Puesto,
                AreaDestino = (areaDestFinal ?? string.Empty).ToUpperInvariant(),
                PuestoDestino = puestoDestFinal.ToUpperInvariant(),
                FechaRegistro = postulante.FechaCreacion
            };
        }

        postulante.Password = ProteccionClaves.Proteger(postulante, claveTemporal);

        // Asignar pruebas
        var listaEv = new List<EvaluacionAsignada>();

        var pruebasAAsignar = request.Pruebas != null && request.Pruebas.Any()
            ? request.Pruebas
            : catalogo.Select(c => new AsignacionPruebaConfig { CodigoPrueba = c.Codigo, MinutosDuracion = c.MinutosSugeridos }).ToList();

        foreach (var pConfig in pruebasAAsignar)
        {
            var cat = catalogo.FirstOrDefault(c => c.Codigo.Equals(pConfig.CodigoPrueba.Trim(), StringComparison.OrdinalIgnoreCase));
            if (cat != null)
            {
                listaEv.Add(new EvaluacionAsignada
                {
                    PostulanteId = postulante.Id,
                    CodigoPrueba = cat.Codigo,
                    TituloPrueba = cat.Titulo,
                    DescripcionPrueba = cat.Descripcion,
                    TipoPrueba = cat.TipoPrueba,
                    MinutosDuracion = pConfig.MinutosDuracion > 0 ? pConfig.MinutosDuracion : cat.MinutosSugeridos,
                    Estado = EstadoEvaluacion.Pendiente
                });
            }
        }

        await _postulanteRepo.CrearConEvaluacionesAsync(postulante, listaEv);
        if (_areasPuestosRepo != null)
        {
            await _areasPuestosRepo.RegistrarSiNoExisteAsync(postulante.AreaTrabajo, postulante.Puesto);
            if (postulante.CambioPuesto != null)
                await _areasPuestosRepo.RegistrarSiNoExisteAsync(postulante.CambioPuesto.AreaDestino, postulante.CambioPuesto.PuestoDestino);
        }

        // Envío de correo
        if (request.EnviarCorreoInmediato)
        {
            await EnviarAccesoAsync(postulante, claveTemporal);
        }

        return new PostulanteResumenDto
        {
            TipoPostulante = postulante.TipoPostulante, AreaTrabajo = postulante.AreaTrabajo, FuenteReclutamiento = postulante.FuenteReclutamiento,
            Id = postulante.Id,
            Dni = postulante.Dni,
            NombreCompleto = postulante.NombreCompleto,
            Email = postulante.Email,
            Puesto = postulante.Puesto,
            ProcesoId = postulante.ProcesoId,
            Encargado = postulante.Encargado,
            Modalidad = postulante.Modalidad,
            CodigoTrabajador = postulante.CambioPuesto?.CodigoTrabajador,
            MotivoCambio = postulante.CambioPuesto?.Motivo,
            AreaDestino = postulante.CambioPuesto?.AreaDestino,
            PuestoDestino = postulante.CambioPuesto?.PuestoDestino,
            EstadoGeneral = "No iniciado",
            PruebasPendientes = listaEv.Count,
            TotalPruebas = listaEv.Count,
            FechaEnvioCorreo = postulante.FechaEnvioCorreo,
            EstadoEnvioCorreo = postulante.EstadoEnvioCorreo,
            FechaCreacion = postulante.FechaCreacion
        };
    }

    public async Task<int> AsignarPruebasAdicionalesAsync(Guid postulanteId, List<AsignacionPruebaConfig> pruebas)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (postulante == null) throw new DomainException("Postulante no encontrado.");
        if (pruebas == null || pruebas.Count == 0) throw new DomainException("Seleccione al menos una prueba.");
        if (pruebas.Any(p => p == null || string.IsNullOrWhiteSpace(p.CodigoPrueba) || p.MinutosDuracion < 1 || p.MinutosDuracion > 120))
            throw new DomainException("Cada prueba debe tener un código válido y una duración entre 1 y 120 minutos.");
        if (pruebas.Select(p => p.CodigoPrueba.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != pruebas.Count)
            throw new DomainException("No se puede seleccionar una prueba más de una vez.");

        var catalogo = await _catalogoRepo.ObtenerTodasAsync();
        var nuevas = new List<EvaluacionAsignada>();
        foreach (var config in pruebas)
        {
            var cat = catalogo.FirstOrDefault(c => c.Codigo.Equals(config.CodigoPrueba.Trim(), StringComparison.OrdinalIgnoreCase));
            if (cat == null) throw new DomainException("Una de las pruebas seleccionadas no existe en el catálogo.");
            nuevas.Add(new EvaluacionAsignada { PostulanteId = postulanteId, CodigoPrueba = cat.Codigo, TituloPrueba = cat.Titulo, DescripcionPrueba = cat.Descripcion, TipoPrueba = cat.TipoPrueba, MinutosDuracion = config.MinutosDuracion, Estado = EstadoEvaluacion.Pendiente });
        }
        if (!await _evaluacionRepo.CrearSiNoExistenAsync(postulanteId, nuevas))
            throw new DomainException("Una prueba seleccionada ya está asignada. Actualice el expediente e inténtelo de nuevo.");
        return nuevas.Count;
    }

    public async Task<bool> ReenviarAccesoAsync(Guid postulanteId)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (postulante == null)
            throw new DomainException("Postulante no encontrado.");

        if (postulante.Password.StartsWith("BLOQUEADO-", StringComparison.Ordinal))
            throw new DomainException("El acceso está bloqueado. Debe restablecerlo antes de enviar un enlace.");
        // La clave almacenada es un hash: se genera una nueva para reenviarla.
        var nuevaPassword = ProteccionClaves.GenerarTemporal();
        postulante.Password = ProteccionClaves.Proteger(postulante, nuevaPassword);
        postulante.EstadoEnvioCorreo = "Pendiente";
        await _postulanteRepo.ActualizarAsync(postulante);
        return await EnviarAccesoAsync(postulante, nuevaPassword);
    }

    private async Task<bool> EnviarAccesoAsync(Postulante postulante, string claveTemporal)
    {
        string enlace = _configuration["Portal:Url"] ?? throw new InvalidOperationException("Configura Portal:Url con la dirección del portal.");
        bool enviado = await _emailService.EnviarAccesoPostulanteAsync(
            postulante.Email,
            postulante.NombreCompleto,
            postulante.Dni,
            claveTemporal,
            enlace
        );

        if (enviado)
        {
            postulante.FechaEnvioCorreo = DateTime.UtcNow;
            postulante.EstadoEnvioCorreo = "Enviado";
        }
        else postulante.EstadoEnvioCorreo = "Error";
        await _postulanteRepo.ActualizarAsync(postulante);

        return enviado;
    }

    public async Task<string> RestablecerAccesoAsync(Guid postulanteId)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (postulante == null)
            throw new DomainException("Postulante no encontrado.");

        string nuevaPassword = GenerarClaveReenvio(postulante);
        postulante.Password = ProteccionClaves.Proteger(postulante, nuevaPassword);
        postulante.TokenAcceso = Guid.NewGuid().ToString("N");
        postulante.EstadoEnvioCorreo = "Pendiente";
        postulante.FechaEnvioCorreo = DateTime.UtcNow;
        await _postulanteRepo.ActualizarAsync(postulante);

        await EnviarAccesoAsync(postulante, nuevaPassword);
        return nuevaPassword;
    }

    private static string GenerarClaveReenvio(Postulante postulante)
    {
        var soloLetras = new string((postulante.Nombres ?? string.Empty).Where(char.IsLetter).Take(2).ToArray()).ToLowerInvariant();
        if (soloLetras.Length == 0) soloLetras = "hp";
        return $"{postulante.Dni}{soloLetras}{Random.Shared.Next(1, 9)}";
    }

    public async Task<List<ReporteFilaExcelDto>> GenerarReporteExportacionAsync()
    {
        var postulantes = await _postulanteRepo.ObtenerTodosAsync();
        var evaluacionesPorPostulante = (await _evaluacionRepo.ObtenerTodasAsync()).ToLookup(e => e.PostulanteId);
        var (gruposDisc, itemsIc, itemsAnalogias, itemsComprension) = await ObtenerCriteriosCatalogoAsync();
        var resultado = new List<ReporteFilaExcelDto>();

        foreach (var p in postulantes)
        {
            foreach (var e in evaluacionesPorPostulante[p.Id])
            {
                var (discRes, icRes, waisRes, resumenCalculado, _) = CalcularAnalisisEvaluacion(e, gruposDisc, itemsIc, itemsAnalogias, itemsComprension);
                resultado.Add(new ReporteFilaExcelDto
                {
                    PostulanteId = p.Id,
                    Modalidad = string.IsNullOrWhiteSpace(p.Modalidad) ? "Postulante" : p.Modalidad,
                    CodigoTrabajador = p.CambioPuesto?.CodigoTrabajador,
                    MotivoCambio = p.CambioPuesto?.Motivo,
                    AreaTrabajo = p.AreaTrabajo,
                    AreaDestino = p.CambioPuesto?.AreaDestino,
                    PuestoDestino = p.CambioPuesto?.PuestoDestino,
                    Dni = p.Dni,
                    Nombres = p.Nombres,
                    Apellidos = p.Apellidos,
                    Puesto = p.Puesto,
                    Proceso = p.ProcesoId,
                    Prueba = e.TituloPrueba,
                    TipoPrueba = e.TipoPrueba.ToString(),
                    EstadoPrueba = e.Estado.ToString(),
                    FechaInicio = e.FechaInicio?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-",
                    FechaFin = e.FechaFin?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-",
                    MinutosUtilizados = e.MinutosUtilizados,
                    CondicionCierre = e.CondicionFin?.ToString() ?? "-",
                    Resultado = resumenCalculado ?? e.ResultadoResumen ?? (e.Estado == EstadoEvaluacion.Completado ? "Completado" : "Pendiente"),
                    AnalisisDisc = discRes,
                    AnalisisDominos = e.TipoPrueba == TipoPrueba.DominosTIG && e.CodigoPrueba == "DOMINOS-TIG2" && e.Estado == EstadoEvaluacion.Completado ? DominosCalculator.Calcular(e.RespuestasJson) : null,
                    AnalisisInstrucciones = icRes,
                    AnalisisWais = waisRes
                });
            }
        }

        return resultado;
    }

    private async Task<(List<GrupoDisc>? GruposDisc, List<ItemInstruccionCompleja>? ItemsIc, List<ItemAnalogiaWais>? ItemsAnalogias, List<ItemComprensionWais>? ItemsComprension)> ObtenerCriteriosCatalogoAsync()
    {
        var todas = await _catalogoRepo.ObtenerTodasAsync();
        var gruposDisc = todas.FirstOrDefault(c => c.TipoPrueba == TipoPrueba.DISC)?.ContenidoEstructurado as List<GrupoDisc>;
        var itemsIc = todas.FirstOrDefault(c => c.TipoPrueba == TipoPrueba.InstruccionesComplejas)?.ContenidoEstructurado as List<ItemInstruccionCompleja>;
        var itemsAnalogias = todas.FirstOrDefault(c => c.TipoPrueba == TipoPrueba.AnalogiasWAIS)?.ContenidoEstructurado as List<ItemAnalogiaWais>;
        var itemsComprension = todas.FirstOrDefault(c => c.TipoPrueba == TipoPrueba.ComprensionWAIS)?.ContenidoEstructurado as List<ItemComprensionWais>;
        return (gruposDisc, itemsIc, itemsAnalogias, itemsComprension);
    }

    private static (DiscResultado? Disc, InstruccionesResultado? Ic, WaisResultado? Wais, string? Resumen, int? Puntaje) CalcularAnalisisEvaluacion(
        EvaluacionAsignada e,
        List<GrupoDisc>? gruposDisc,
        List<ItemInstruccionCompleja>? itemsIc,
        List<ItemAnalogiaWais>? itemsAnalogias,
        List<ItemComprensionWais>? itemsComprension)
    {
        if (e.Estado == EstadoEvaluacion.Pendiente && string.IsNullOrWhiteSpace(e.RespuestasJson))
            return (null, null, null, null, null);

        var respuestas = string.IsNullOrWhiteSpace(e.RespuestasJson) ? "{}" : e.RespuestasJson;

        if (e.TipoPrueba == TipoPrueba.DominosTIG && e.CodigoPrueba == "DOMINOS-TIG2" && e.Estado == EstadoEvaluacion.Completado)
        {
            var dominos = DominosCalculator.Calcular(respuestas);
            return (null, null, null, $"TIG-2: {dominos.Aciertos} puntos ({dominos.RangoCategorico}) | Correctos: {dominos.Aciertos}, Incorrectos: {dominos.Incorrectos}, Sin responder: {dominos.Incompletos}", dominos.Aciertos);
        }

        if (e.TipoPrueba == TipoPrueba.DISC && gruposDisc != null)
        {
            var discRes = DiscCalculator.Calcular(respuestas, gruposDisc);
            string resumen = DiscCalculator.FormatearResumen(discRes);
            int? puntaje = discRes.ValidoParaPerfil && int.TryParse(discRes.CodigoSegmento, out int cod) ? cod : null;
            return (discRes, null, null, resumen, puntaje);
        }

        if (e.TipoPrueba == TipoPrueba.InstruccionesComplejas && itemsIc != null)
        {
            var icRes = InstruccionesComplejasCalculator.Calcular(respuestas, itemsIc);
            string resumen = InstruccionesComplejasCalculator.FormatearResumen(icRes);
            return (null, icRes, null, resumen, icRes.PuntajeBruto);
        }

        if (e.TipoPrueba == TipoPrueba.AnalogiasWAIS && itemsAnalogias != null)
        {
            var waisRes = WaisCalculator.CalcularAnalogias(respuestas, itemsAnalogias);
            return (null, null, waisRes, WaisCalculator.FormatearResumen(waisRes), waisRes.PuntajeEscalar);
        }

        if (e.TipoPrueba == TipoPrueba.ComprensionWAIS && itemsComprension != null)
        {
            var waisRes = WaisCalculator.CalcularComprension(respuestas, itemsComprension);
            return (null, null, waisRes, WaisCalculator.FormatearResumen(waisRes), waisRes.PuntajeEscalar);
        }

        return (null, null, null, null, null);
    }

    private static int OrdenPrueba(TipoPrueba tipo) => tipo switch
    {
        TipoPrueba.DISC => 0,
        TipoPrueba.InstruccionesComplejas => 1,
        TipoPrueba.Wartegg => 2,
        TipoPrueba.DominosTIG => 3,
        TipoPrueba.AnalogiasWAIS => 4,
        TipoPrueba.ComprensionWAIS => 5,
        _ => 6
    };

    public Task<PostulanteCv?> ObtenerCvPostulanteAsync(Guid postulanteId)
    {
        return _postulanteRepo.ObtenerCvPorPostulanteIdAsync(postulanteId);
    }
}
