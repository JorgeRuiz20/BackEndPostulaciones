using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;

namespace BackendRRHH.Application.Services;

public class CatalogoService : ICatalogoUseCase
{
    private readonly ICatalogoPruebasRepository _catalogoRepo;
    private readonly ICatalogoAreasPuestosRepository _areasPuestosRepo;

    public CatalogoService(
        ICatalogoPruebasRepository catalogoRepo,
        ICatalogoAreasPuestosRepository areasPuestosRepo)
    {
        _catalogoRepo = catalogoRepo;
        _areasPuestosRepo = areasPuestosRepo;
    }

    public async Task<List<PruebaCatalogoDto>> ObtenerPruebasAsync()
    {
        var pruebas = await _catalogoRepo.ObtenerTodasAsync();
        return pruebas.Select(p => new PruebaCatalogoDto
        {
            Codigo = p.Codigo,
            Titulo = p.Titulo,
            Descripcion = p.Descripcion,
            TipoPrueba = p.TipoPrueba,
            MinutosSugeridos = p.MinutosSugeridos,
            TotalItems = p.TotalItems,
            Instrucciones = p.Instrucciones,
            Contenido = ContenidoPublico(p.ContenidoEstructurado)
        }).ToList();
    }

    public async Task<PruebaCatalogoDto?> ObtenerPruebaPorCodigoAsync(string codigo)
    {
        var p = await _catalogoRepo.ObtenerPorCodigoAsync(codigo);
        if (p == null) return null;

        return new PruebaCatalogoDto
        {
            Codigo = p.Codigo,
            Titulo = p.Titulo,
            Descripcion = p.Descripcion,
            TipoPrueba = p.TipoPrueba,
            MinutosSugeridos = p.MinutosSugeridos,
            TotalItems = p.TotalItems,
            Instrucciones = p.Instrucciones,
            Contenido = ContenidoPublico(p.ContenidoEstructurado)
        };
    }

    public Task<CatalogoAreasPuestosDto> ObtenerAreasYPuestosAsync() =>
        _areasPuestosRepo.ObtenerCatalogoAsync();

    private static object? ContenidoPublico(object? contenido) => contenido switch
    {
        List<GrupoDisc> grupos => grupos.Select(g => new { g.Numero, Palabras = g.Palabras.Select(p => new { p.Palabra }).ToArray() }).ToArray(),
        List<ItemDominosTig> items => items.Select(i => new { i.Numero, i.PaginaCuadernillo, i.ImagenUrl }).ToArray(),
        List<ItemAnalogiaWais> analogias => analogias.Select(a => new
        {
            a.Numero,
            a.Concepto1,
            a.Concepto2,
            Alternativas = a.Alternativas.Select(alt => new { alt.Id, alt.Texto }).ToArray()
        }).ToArray(),
        List<ItemComprensionWais> comprension => comprension.Select(c => new
        {
            c.Numero,
            c.Pregunta,
            Alternativas = c.Alternativas.Select(alt => new { alt.Id, alt.Texto }).ToArray()
        }).ToArray(),
        _ => contenido
    };
}
