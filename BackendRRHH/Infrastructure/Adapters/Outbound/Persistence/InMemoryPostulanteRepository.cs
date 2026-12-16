using System.Collections.Concurrent;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence;

public class InMemoryPostulanteRepository : IPostulanteRepository
{
    public Task CrearConEvaluacionesAsync(Postulante postulante, IReadOnlyCollection<EvaluacionAsignada> evaluaciones) => throw new NotSupportedException("El registro requiere persistencia transaccional.");
    public Task<bool> CerrarSesionYPausarAsync(Guid postulanteId, Guid? evaluacionId, string? respuestas) => throw new NotSupportedException("El cierre requiere persistencia transaccional.");
    public Task GuardarCvAsync(PostulanteCv cv) => Task.CompletedTask;
    public Task<PostulanteCv?> ObtenerCvPorPostulanteIdAsync(Guid postulanteId) => Task.FromResult<PostulanteCv?>(null);
    public Task<Dictionary<Guid, string>> ObtenerNombresCvAsync() => Task.FromResult(new Dictionary<Guid, string>());
    private readonly ConcurrentDictionary<Guid, Postulante> _postulantes = new();

    public InMemoryPostulanteRepository()
    {
        // Precargar datos demostrativos
        var demo1 = new Postulante
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Dni = "12345678",
            Nombres = "Carlos",
            Apellidos = "Mendoza Quispe",
            Email = "carlos.mendoza@ejemplo.com",
            Puesto = "Operario de Costura Industrial",
            ProcesoId = "PROC-2026-HIALPESA-01",
            TokenAcceso = "token-demo-12345678",
            Password = "12345678",
            FechaEnvioCorreo = DateTime.UtcNow.AddHours(-2),
            EstadoEnvioCorreo = "Enviado",
            FechaCreacion = DateTime.UtcNow.AddDays(-1),
            Activo = true
        };

        var demo2 = new Postulante
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Dni = "87654321",
            Nombres = "María",
            Apellidos = "Flores Ramos",
            Email = "maria.flores@ejemplo.com",
            Puesto = "Supervisora de Calidad Textil",
            ProcesoId = "PROC-2026-HIALPESA-01",
            TokenAcceso = "token-demo-87654321",
            Password = "87654321",
            FechaEnvioCorreo = DateTime.UtcNow.AddDays(-1),
            EstadoEnvioCorreo = "Enviado",
            FechaCreacion = DateTime.UtcNow.AddDays(-2),
            Activo = true
        };

        _postulantes[demo1.Id] = demo1;
        _postulantes[demo2.Id] = demo2;
    }

    public Task<List<Postulante>> ObtenerTodosAsync()
    {
        return Task.FromResult(_postulantes.Values.Where(p => p.Activo).ToList());
    }

    public Task<Postulante?> ObtenerPorIdAsync(Guid id)
    {
        _postulantes.TryGetValue(id, out var p);
        return Task.FromResult(p);
    }

    public Task<Postulante?> ObtenerPorDniAsync(string dni)
    {
        var p = _postulantes.Values.FirstOrDefault(x => x.Dni.Equals(dni, StringComparison.OrdinalIgnoreCase) && x.Activo);
        return Task.FromResult(p);
    }

    public Task<Postulante?> ObtenerPorDniYModalidadAsync(string dni, string modalidad)
    {
        var p = _postulantes.Values.FirstOrDefault(x => x.Dni.Equals(dni, StringComparison.OrdinalIgnoreCase) && x.Modalidad.Equals(modalidad, StringComparison.OrdinalIgnoreCase) && x.Activo);
        return Task.FromResult(p);
    }

    public Task<Postulante?> ObtenerPorTokenAsync(string token)
    {
        var p = _postulantes.Values.FirstOrDefault(x => x.TokenAcceso.Equals(token, StringComparison.OrdinalIgnoreCase) && x.Activo);
        return Task.FromResult(p);
    }

    public Task CrearAsync(Postulante postulante)
    {
        _postulantes[postulante.Id] = postulante;
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Postulante postulante)
    {
        _postulantes[postulante.Id] = postulante;
        return Task.CompletedTask;
    }

    public Task EliminarAsync(Guid id)
    {
        if (_postulantes.TryGetValue(id, out var p))
        {
            p.Activo = false;
        }
        return Task.CompletedTask;
    }
}
