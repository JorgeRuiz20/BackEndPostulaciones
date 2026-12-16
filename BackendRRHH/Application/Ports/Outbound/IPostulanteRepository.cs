using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Application.Ports.Outbound;

public interface IPostulanteRepository
{
    Task<bool> CerrarSesionYPausarAsync(Guid postulanteId, Guid? evaluacionId, string? respuestas);
    Task<List<Postulante>> ObtenerTodosAsync();
    Task<Postulante?> ObtenerPorIdAsync(Guid id);
    Task<Postulante?> ObtenerPorDniAsync(string dni);
    Task<Postulante?> ObtenerPorDniYModalidadAsync(string dni, string modalidad);
    Task<Postulante?> ObtenerPorTokenAsync(string token);
    Task CrearAsync(Postulante postulante);
    Task CrearConEvaluacionesAsync(Postulante postulante, IReadOnlyCollection<EvaluacionAsignada> evaluaciones);
    Task ActualizarAsync(Postulante postulante);
    Task EliminarAsync(Guid id);
    Task GuardarCvAsync(PostulanteCv cv);
    Task<PostulanteCv?> ObtenerCvPorPostulanteIdAsync(Guid postulanteId);
    Task<Dictionary<Guid, string>> ObtenerNombresCvAsync();
}
