using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Productos.ObtenerProductos;

public sealed class ObtenerProductosHandler
{
    private readonly IProductoRepository _productoRepository;

    public ObtenerProductosHandler(IProductoRepository productoRepository)
    {
        _productoRepository = productoRepository;
    }

    public async Task<IReadOnlyList<ProductoResponse>> HandleAsync(
        ObtenerProductosQuery query,
        CancellationToken cancellationToken = default)
    {
        var (busqueda, categoria) = NormalizarFiltros(query);

        var productos = await _productoRepository.ListarAsync(
            busqueda,
            categoria,
            query.SoloBajoStock,
            cancellationToken);

        return productos.Select(producto => ProductoResponse.Desde(producto)).ToList();
    }

    public async Task<PaginaResultado<ProductoResponse>> HandlePaginadoAsync(
        ObtenerProductosQuery query,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (busqueda, categoria) = NormalizarFiltros(query);
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var productos = await _productoRepository.ListarPaginadoAsync(
            busqueda,
            categoria,
            query.SoloBajoStock,
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _productoRepository.ContarAsync(
            busqueda,
            categoria,
            query.SoloBajoStock,
            cancellationToken);

        var items = productos.Select(producto => ProductoResponse.Desde(producto)).ToList();
        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }

    private static (string? Busqueda, string? Categoria) NormalizarFiltros(ObtenerProductosQuery query)
    {
        var busqueda = string.IsNullOrWhiteSpace(query.Busqueda) ? null : query.Busqueda.Trim();
        var categoria = string.IsNullOrWhiteSpace(query.Categoria) ||
                        string.Equals(query.Categoria.Trim(), "Todas", StringComparison.OrdinalIgnoreCase)
            ? null
            : query.Categoria.Trim();

        return (busqueda, categoria);
    }
}
