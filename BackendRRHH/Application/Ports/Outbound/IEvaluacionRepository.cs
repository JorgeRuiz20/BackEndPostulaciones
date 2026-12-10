using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface IEvaluacionRepository
{
    Task<List<EvaluacionAsignada>> ObtenerPorPostulanteIdAsync(Guid postulanteId);
    Task<EvaluacionAsignada?> ObtenerPorIdAsync(Guid id);
    Task<List<EvaluacionAsignada>> ObtenerTodasAsync();
    Task CrearAsync(EvaluacionAsignada evaluacion);
    Task CrearRangoAsync(IEnumerable<EvaluacionAsignada> evaluaciones);
    Task<bool> CrearSiNoExistenAsync(Guid postulanteId, IReadOnlyCollection<EvaluacionAsignada> evaluaciones);
    Task ActualizarAsync(EvaluacionAsignada evaluacion);
}
