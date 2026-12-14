using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BackendRRHH.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Postulante,RecursosHumanos,Administrador,SuperAdmin")]
public class CatalogoController : ControllerBase
{
    private readonly ICatalogoUseCase _catalogoUseCase;

    public CatalogoController(ICatalogoUseCase catalogoUseCase)
    {
        _catalogoUseCase = catalogoUseCase;
    }

    [HttpGet("pruebas")]
    public async Task<ActionResult<List<PruebaCatalogoDto>>> ObtenerPruebas()
    {
        var pruebas = await _catalogoUseCase.ObtenerPruebasAsync();
        return Ok(pruebas);
    }

    [HttpGet("pruebas/{codigo}")]
    public async Task<ActionResult<PruebaCatalogoDto>> ObtenerPruebaPorCodigo(string codigo)
    {
        var prueba = await _catalogoUseCase.ObtenerPruebaPorCodigoAsync(codigo);
        if (prueba == null)
            return NotFound(new { mensaje = "Prueba no encontrada en el catálogo." });

        return Ok(prueba);
    }

    [HttpGet("areas-puestos")]
    [Authorize(Roles = "RecursosHumanos,Administrador,SuperAdmin")]
    public async Task<ActionResult<CatalogoAreasPuestosDto>> ObtenerAreasYPuestos()
    {
        var catalogo = await _catalogoUseCase.ObtenerAreasYPuestosAsync();
        return Ok(catalogo);
    }
}
