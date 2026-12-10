using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Application.Ports.Inbound;

public interface IEvaluacionesPostulanteUseCase
{
    Task<EstadoGeneralPostulanteDto> ObtenerMisEvaluacionesAsync(Guid postulanteId);
    Task<IniciarEvaluacionResponse> IniciarEvaluacionAsync(Guid evaluacionId, Guid postulanteId);
    Task<bool> GuardarAvanceAsync(Guid evaluacionId, Guid postulanteId, GuardarAvanceRequest request);
    Task<bool> FinalizarEvaluacionAsync(Guid evaluacionId, Guid postulanteId, FinalizarEvaluacionRequest request);
    Task<EvaluacionResumenDto> ObtenerEstadoEvaluacionAsync(Guid evaluacionId, Guid postulanteId);
}
