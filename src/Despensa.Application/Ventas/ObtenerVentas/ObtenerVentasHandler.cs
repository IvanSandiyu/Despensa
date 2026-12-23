using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Ventas.ObtenerVentas;

public sealed class ObtenerVentasHandler
{
    private readonly IVentaRepository _ventaRepository;

    public ObtenerVentasHandler(IVentaRepository ventaRepository)
    {
        _ventaRepository = ventaRepository;
    }

    public async Task<IReadOnlyList<VentaResponse>> HandleAsync(
        ObtenerVentasQuery query,
        CancellationToken cancellationToken = default)
    {
        var ventas = await _ventaRepository.ListarAsync(cancellationToken);
        return ventas.Select(VentaResponse.Desde).ToList();
    }

    public async Task<PaginaResultado<VentaResponse>> HandlePaginadoAsync(
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var ventas = await _ventaRepository.ListarPaginadoAsync(
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _ventaRepository.ContarAsync(cancellationToken);

        var items = ventas.Select(VentaResponse.Desde).ToList();
        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }
}
