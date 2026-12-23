using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BackendRRHH.Infrastructure.Adapters.Inbound.Web.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/postulacion-publica")]
public class PostulacionPublicaController : ControllerBase
{
    private readonly ISolicitudesUseCase _solicitudes;

    public PostulacionPublicaController(ISolicitudesUseCase solicitudes)
    {
        _solicitudes = solicitudes;
    }

    [HttpGet("validar-dni/{dni}")]
    [EnableRateLimiting("validar-dni")]
    public async Task<ActionResult<ValidacionDniResponse>> ValidarDni(string dni)
    {
        var result = await _solicitudes.ValidarDniAsync(dni);
        return Ok(result);
    }

    [HttpPost]
    [EnableRateLimiting("postulacion-publica")]
    public async Task<ActionResult<SolicitudPostulacionDto>> EnviarSolicitud([FromBody] CrearSolicitudPublicaRequest request)
    {
        var creada = await _solicitudes.CrearSolicitudPublicaAsync(request);
        return Ok(creada);
    }
}
