using BackendRRHH.Application.DTOs;
using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Inbound;

public interface IRRHHUseCase
{
    Task<List<PostulanteResumenDto>> ObtenerPostulantesAsync(string? busqueda = null, string? estado = null);
    Task<DetallePostulanteDto?> ObtenerDetallePostulanteAsync(Guid postulanteId);
    Task<PostulanteResumenDto> CrearPostulanteYAsignarAsync(CrearPostulanteRequest request);
    Task<int> AsignarPruebasAdicionalesAsync(Guid postulanteId, List<AsignacionPruebaConfig> pruebas);
    Task<bool> ReenviarAccesoAsync(Guid postulanteId);
    Task<string> RestablecerAccesoAsync(Guid postulanteId);
    Task<List<ReporteFilaExcelDto>> GenerarReporteExportacionAsync();
    Task<PostulanteCv?> ObtenerCvPostulanteAsync(Guid postulanteId);
}
