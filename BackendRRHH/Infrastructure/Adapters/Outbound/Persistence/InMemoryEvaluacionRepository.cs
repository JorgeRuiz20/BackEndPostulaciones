using System.Collections.Concurrent;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Enums;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence;

public class InMemoryEvaluacionRepository : IEvaluacionRepository
{
    private readonly ConcurrentDictionary<Guid, EvaluacionAsignada> _evaluaciones = new();
    private readonly object _asignacionLock = new();

    public InMemoryEvaluacionRepository()
    {
        var postulante1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Evaluaciones para Carlos Mendoza (Postulante 1)
        var ev1 = new EvaluacionAsignada
        {
            Id = Guid.Parse("a1111111-1111-1111-1111-111111111111"),
            PostulanteId = postulante1Id,
            CodigoPrueba = "DOMINOS-TIG2",
            TituloPrueba = "Prueba de Razonamiento Lógico (Dominós TIG-2)",
            DescripcionPrueba = "Test de inteligencia general y razonamiento lógico secuencial con 50 ejercicios de fichas de dominó.",
            TipoPrueba = TipoPrueba.DominosTIG,
            Estado = EstadoEvaluacion.Pendiente,
            MinutosDuracion = 30,
            FechaAsignacion = DateTime.UtcNow.AddHours(-2)
        };

        var ev2 = new EvaluacionAsignada
        {
            Id = Guid.Parse("a2222222-2222-2222-2222-222222222222"),
            PostulanteId = postulante1Id,
            CodigoPrueba = "DISC-HIALPESA",
            TituloPrueba = "Sistema de Perfil Personal (Test DISC)",
            DescripcionPrueba = "Evaluación de tendencias de comportamiento y estilo de comunicación en ambiente laboral (28 grupos).",
            TipoPrueba = TipoPrueba.DISC,
            Estado = EstadoEvaluacion.Pendiente,
            MinutosDuracion = 20,
            FechaAsignacion = DateTime.UtcNow.AddHours(-2)
        };

        var ev3 = new EvaluacionAsignada
        {
            Id = Guid.Parse("a3333333-3333-3333-3333-333333333333"),
            PostulanteId = postulante1Id,
            CodigoPrueba = "WAIS-ANALOGIAS",
            TituloPrueba = "Prueba de Analogías Verbales (WAIS-IV)",
            DescripcionPrueba = "Evaluación de capacidad de abstracción, conceptualización y razonamiento verbal (18 ítems).",
            TipoPrueba = TipoPrueba.AnalogiasWAIS,
            Estado = EstadoEvaluacion.Pendiente,
            MinutosDuracion = 20,
            FechaAsignacion = DateTime.UtcNow.AddHours(-2)
        };

        var ev4 = new EvaluacionAsignada
        {
            Id = Guid.Parse("a4444444-4444-4444-4444-444444444444"),
            PostulanteId = postulante1Id,
            CodigoPrueba = "WAIS-COMPRENSION",
            TituloPrueba = "Prueba de Comprensión y Juicio Social (WAIS-IV)",
            DescripcionPrueba = "Evaluación del juicio social, sentido común y comprensión de normas prácticas (17 preguntas).",
            TipoPrueba = TipoPrueba.ComprensionWAIS,
            Estado = EstadoEvaluacion.Pendiente,
            MinutosDuracion = 25,
            FechaAsignacion = DateTime.UtcNow.AddHours(-2)
        };

        var ev5 = new EvaluacionAsignada
        {
            Id = Guid.Parse("a5555555-5555-5555-5555-555555555555"),
            PostulanteId = postulante1Id,
            CodigoPrueba = "WARTEGG-8",
            TituloPrueba = "Test Proyectivo Gráfico de Wartegg (8 Campos)",
            DescripcionPrueba = "Evaluación de personalidad, dinamismo y resolución mediante dibujo libre en 8 cuadrantes.",
            TipoPrueba = TipoPrueba.Wartegg,
            Estado = EstadoEvaluacion.Pendiente,
            MinutosDuracion = 30,
            FechaAsignacion = DateTime.UtcNow.AddHours(-2)
        };

        _evaluaciones[ev1.Id] = ev1;
        _evaluaciones[ev2.Id] = ev2;
        _evaluaciones[ev3.Id] = ev3;
        _evaluaciones[ev4.Id] = ev4;
        _evaluaciones[ev5.Id] = ev5;
    }

    public Task<List<EvaluacionAsignada>> ObtenerPorPostulanteIdAsync(Guid postulanteId)
    {
        var evs = _evaluaciones.Values.Where(e => e.PostulanteId == postulanteId).OrderBy(e => e.FechaAsignacion).ToList();
        return Task.FromResult(evs);
    }

    public Task<EvaluacionAsignada?> ObtenerPorIdAsync(Guid id)
    {
        _evaluaciones.TryGetValue(id, out var ev);
        return Task.FromResult(ev);
    }

    public Task<List<EvaluacionAsignada>> ObtenerTodasAsync()
    {
        return Task.FromResult(_evaluaciones.Values.ToList());
    }

    public Task CrearAsync(EvaluacionAsignada evaluacion)
    {
        _evaluaciones[evaluacion.Id] = evaluacion;
        return Task.CompletedTask;
    }

    public Task CrearRangoAsync(IEnumerable<EvaluacionAsignada> evaluaciones)
    {
        foreach (var ev in evaluaciones)
        {
            _evaluaciones[ev.Id] = ev;
        }
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(EvaluacionAsignada evaluacion)
    {
        _evaluaciones[evaluacion.Id] = evaluacion;
        return Task.CompletedTask;
    }

    public Task<bool> CrearSiNoExistenAsync(Guid postulanteId, IReadOnlyCollection<EvaluacionAsignada> evaluaciones)
    {
        lock (_asignacionLock)
        {
            if (evaluaciones.Any(e => _evaluaciones.Values.Any(x => x.PostulanteId == postulanteId && x.CodigoPrueba.Equals(e.CodigoPrueba, StringComparison.OrdinalIgnoreCase))))
                return Task.FromResult(false);
            foreach (var ev in evaluaciones) _evaluaciones[ev.Id] = ev;
            return Task.FromResult(true);
        }
    }
}
