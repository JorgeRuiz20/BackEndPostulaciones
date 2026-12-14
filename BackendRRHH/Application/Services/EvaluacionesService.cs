using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Enums;
using BackendRRHH.Domain.Exceptions;
using BackendRRHH.Domain.Services;

namespace BackendRRHH.Application.Services;

public class EvaluacionesService : IEvaluacionesPostulanteUseCase
{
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
    private readonly IEvaluacionRepository _evaluacionRepo;
    private readonly IPostulanteRepository _postulanteRepo;
    private readonly ICatalogoPruebasRepository _catalogoRepo;

    public EvaluacionesService(
        IEvaluacionRepository evaluacionRepo,
        IPostulanteRepository postulanteRepo,
        ICatalogoPruebasRepository catalogoRepo)
    {
        _evaluacionRepo = evaluacionRepo;
        _postulanteRepo = postulanteRepo;
        _catalogoRepo = catalogoRepo;
    }

    public async Task<EstadoGeneralPostulanteDto> ObtenerMisEvaluacionesAsync(Guid postulanteId)
    {
        var postulante = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
        if (postulante == null)
            throw new DomainException("Postulante no encontrado.");

        var evaluaciones = (await _evaluacionRepo.ObtenerPorPostulanteIdAsync(postulanteId))
            .OrderBy(e => e.Estado == EstadoEvaluacion.EnCurso ? -1 : OrdenPrueba(e.TipoPrueba))
            .ThenBy(e => e.FechaAsignacion)
            .ThenBy(e => e.Id)
            .ToList();

        // Auto-cerrar evaluaciones que hayan superado el tiempo
        foreach (var ev in evaluaciones.Where(e => e.Estado == EstadoEvaluacion.EnCurso && e.EstaVencida))
        {
            await FinalizarEvaluacionAsync(ev.Id, postulanteId, new FinalizarEvaluacionRequest { PorVencimiento = true });
        }

        var dtos = evaluaciones.Select(e => new EvaluacionResumenDto
        {
            Id = e.Id,
            CodigoPrueba = e.CodigoPrueba,
            TituloPrueba = e.TituloPrueba,
            DescripcionPrueba = e.DescripcionPrueba,
            TipoPrueba = e.TipoPrueba,
            Estado = e.Estado,
            MinutosDuracion = e.MinutosDuracion,
            SegundosRestantes = e.SegundosRestantes,
            FechaInicio = e.FechaInicio,
            FechaFin = e.FechaFin,
            MinutosUtilizados = e.MinutosUtilizados,
            RespuestasGuardadas = e.Estado == EstadoEvaluacion.EnCurso ? e.RespuestasJson : null
        }).ToList();

        int completadas = dtos.Count(e => e.Estado == EstadoEvaluacion.Completado);
        int total = dtos.Count;

        return new EstadoGeneralPostulanteDto
        {
            PostulanteId = postulante.Id,
            NombreCompleto = postulante.NombreCompleto,
            Dni = postulante.Dni,
            Puesto = postulante.Puesto,
            TotalAsignadas = total,
            TotalCompletadas = completadas,
            TotalPendientes = dtos.Count(e => e.Estado == EstadoEvaluacion.Pendiente),
            TotalEnCurso = dtos.Count(e => e.Estado == EstadoEvaluacion.EnCurso),
            ProcesoFinalizado = total > 0 && completadas == total,
            Evaluaciones = dtos
        };
    }

    public async Task<IniciarEvaluacionResponse> IniciarEvaluacionAsync(Guid evaluacionId, Guid postulanteId)
    {
        var ev = await _evaluacionRepo.ObtenerPorIdAsync(evaluacionId);
        if (ev == null || ev.PostulanteId != postulanteId)
            throw new DomainException("Evaluación no encontrada para este postulante.");

        if (ev.Estado == EstadoEvaluacion.Completado)
            throw new DomainException("La evaluación ya fue completada.");

        if (ev.Estado == EstadoEvaluacion.Pendiente)
        {
            var todasOrdenadas = (await _evaluacionRepo.ObtenerPorPostulanteIdAsync(postulanteId))
                .OrderBy(e => e.Estado == EstadoEvaluacion.EnCurso ? -1 : OrdenPrueba(e.TipoPrueba))
                .ThenBy(e => e.FechaAsignacion)
                .ThenBy(e => e.Id)
                .ToList();

            if (todasOrdenadas.Any(e => e.Id != ev.Id && e.Estado == EstadoEvaluacion.EnCurso))
                throw new DomainException("Ya tienes una evaluación en curso. Debes finalizarla antes de iniciar otra.");

            int idxActual = todasOrdenadas.FindIndex(e => e.Id == ev.Id);
            if (idxActual > 0 && todasOrdenadas.Take(idxActual).Any(e => e.Estado != EstadoEvaluacion.Completado))
                throw new DomainException("Debes completar las evaluaciones anteriores en orden antes de iniciar esta prueba.");

            ev.Iniciar();
            await _evaluacionRepo.ActualizarAsync(ev);
        }
        else if (ev.EstaVencida)
        {
            await FinalizarEvaluacionAsync(ev.Id, postulanteId, new FinalizarEvaluacionRequest { PorVencimiento = true });
            throw new DomainException("El tiempo límite para esta prueba ha expirado.");
        }

        return new IniciarEvaluacionResponse
        {
            Id = ev.Id,
            Estado = ev.Estado,
            FechaInicio = ev.FechaInicio,
            SegundosRestantes = ev.SegundosRestantes,
            RespuestasPrevias = ev.RespuestasJson
        };
    }

    public async Task<bool> GuardarAvanceAsync(Guid evaluacionId, Guid postulanteId, GuardarAvanceRequest request)
    {
        ValidacionRespuestas.Validar(request.RespuestasJson);
        var ev = await _evaluacionRepo.ObtenerPorIdAsync(evaluacionId);
        if (ev == null || ev.PostulanteId != postulanteId)
            throw new DomainException("Evaluación no encontrada.");

        if (ev.Estado == EstadoEvaluacion.Completado)
            return false;

        if (ev.Estado != EstadoEvaluacion.EnCurso)
            throw new DomainException("La evaluación debe estar en curso para guardar respuestas.");

        if (ev.EstaVencida)
        {
            await FinalizarEvaluacionAsync(ev.Id, postulanteId, new FinalizarEvaluacionRequest { PorVencimiento = true });
            return false;
        }

        ev.GuardarAvance(request.RespuestasJson);
        await _evaluacionRepo.ActualizarAsync(ev);
        return true;
    }

    public async Task<bool> FinalizarEvaluacionAsync(Guid evaluacionId, Guid postulanteId, FinalizarEvaluacionRequest request)
    {
        ValidacionRespuestas.Validar(request.RespuestasJson);
        var ev = await _evaluacionRepo.ObtenerPorIdAsync(evaluacionId);
        if (ev == null || ev.PostulanteId != postulanteId)
            throw new DomainException("Evaluación no encontrada.");

        if (ev.Estado == EstadoEvaluacion.Completado) return true;
        if (ev.Estado != EstadoEvaluacion.EnCurso)
            throw new DomainException("La evaluación debe estar en curso para finalizarla.");

        var condicion = request.PorVencimiento || ev.EstaVencida
            ? CondicionCierre.PorVencimiento
            : CondicionCierre.Manual;

        ev.Finalizar(condicion, ev.EstaVencida ? null : request.RespuestasJson);

        if (ev.TipoPrueba == TipoPrueba.DISC)
        {
            var cat = await _catalogoRepo.ObtenerPorCodigoAsync(ev.CodigoPrueba);
            if (cat?.ContenidoEstructurado is List<GrupoDisc> grupos)
            {
                var discRes = DiscCalculator.Calcular(ev.RespuestasJson, grupos);
                ev.ResultadoResumen = DiscCalculator.FormatearResumen(discRes);
                ev.PuntajeTotal = discRes.ValidoParaPerfil && int.TryParse(discRes.CodigoSegmento, out int cod)
                    ? cod
                    : null;
            }
        }
        else if (ev.TipoPrueba == TipoPrueba.DominosTIG && ev.CodigoPrueba == "DOMINOS-TIG2")
        {
            var resultado = DominosCalculator.Calcular(ev.RespuestasJson);
            ev.PuntajeTotal = resultado.Aciertos;
            ev.ResultadoResumen = $"TIG-2: {resultado.Aciertos} puntos ({resultado.RangoCategorico}) | Correctos: {resultado.Aciertos}, Incorrectos: {resultado.Incorrectos}, Sin responder: {resultado.Incompletos}";
        }
        else if (ev.TipoPrueba == TipoPrueba.InstruccionesComplejas)
        {
            var cat = await _catalogoRepo.ObtenerPorCodigoAsync(ev.CodigoPrueba);
            if (cat?.ContenidoEstructurado is List<ItemInstruccionCompleja> items)
            {
                var icRes = InstruccionesComplejasCalculator.Calcular(ev.RespuestasJson, items);
                ev.ResultadoResumen = InstruccionesComplejasCalculator.FormatearResumen(icRes);
                ev.PuntajeTotal = icRes.PuntajeBruto;
            }
        }
        else if (ev.TipoPrueba == TipoPrueba.AnalogiasWAIS)
        {
            var cat = await _catalogoRepo.ObtenerPorCodigoAsync(ev.CodigoPrueba);
            if (cat?.ContenidoEstructurado is List<ItemAnalogiaWais> items)
            {
                var waisRes = WaisCalculator.CalcularAnalogias(ev.RespuestasJson, items);
                ev.ResultadoResumen = WaisCalculator.FormatearResumen(waisRes);
                ev.PuntajeTotal = waisRes.PuntajeEscalar;
            }
        }
        else if (ev.TipoPrueba == TipoPrueba.ComprensionWAIS)
        {
            var cat = await _catalogoRepo.ObtenerPorCodigoAsync(ev.CodigoPrueba);
            if (cat?.ContenidoEstructurado is List<ItemComprensionWais> items)
            {
                var waisRes = WaisCalculator.CalcularComprension(ev.RespuestasJson, items);
                ev.ResultadoResumen = WaisCalculator.FormatearResumen(waisRes);
                ev.PuntajeTotal = waisRes.PuntajeEscalar;
            }
        }

        await _evaluacionRepo.ActualizarAsync(ev);

        // Si completó todas las pruebas asignadas, bloquear credenciales de un solo uso
        var todas = await _evaluacionRepo.ObtenerPorPostulanteIdAsync(postulanteId);
        if (todas.Any() && todas.All(e => e.Estado == EstadoEvaluacion.Completado))
        {
            var postulante = await _postulanteRepo.ObtenerPorIdAsync(postulanteId);
            if (postulante != null && !postulante.Password.StartsWith("BLOQUEADO-"))
            {
                postulante.Password = $"BLOQUEADO-FINALIZADO-{Guid.NewGuid():N}";
                postulante.TokenAcceso = $"USADO-{Guid.NewGuid():N}";
                await _postulanteRepo.ActualizarAsync(postulante);
            }
        }

        return true;
    }

    public async Task<EvaluacionResumenDto> ObtenerEstadoEvaluacionAsync(Guid evaluacionId, Guid postulanteId)
    {
        var ev = await _evaluacionRepo.ObtenerPorIdAsync(evaluacionId);
        if (ev == null || ev.PostulanteId != postulanteId)
            throw new DomainException("Evaluación no encontrada.");

        if (ev.Estado == EstadoEvaluacion.EnCurso && ev.EstaVencida)
        {
            await FinalizarEvaluacionAsync(ev.Id, postulanteId, new FinalizarEvaluacionRequest { PorVencimiento = true });
        }

        return new EvaluacionResumenDto
        {
            Id = ev.Id,
            CodigoPrueba = ev.CodigoPrueba,
            TituloPrueba = ev.TituloPrueba,
            DescripcionPrueba = ev.DescripcionPrueba,
            TipoPrueba = ev.TipoPrueba,
            Estado = ev.Estado,
            MinutosDuracion = ev.MinutosDuracion,
            SegundosRestantes = ev.SegundosRestantes,
            FechaInicio = ev.FechaInicio,
            FechaFin = ev.FechaFin,
            MinutosUtilizados = ev.MinutosUtilizados,
            RespuestasGuardadas = ev.RespuestasJson
        };
    }
}
