using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Productos.ObtenerProductos;

public sealed class ObtenerProductosHandler
{
    private readonly IProductoRepository _productoRepository;

    public ObtenerProductosHandler(IProductoRepository productoRepository)
    {
        _productoRepository = productoRepository;
    }

    public async Task<IReadOnlyList<ProductoResponse>> HandleAsync(ObtenerProductosQuery query, CancellationToken cancellationToken = default)
    {
        var busqueda = string.IsNullOrWhiteSpace(query.Busqueda) ? null : query.Busqueda.Trim();

        var categoria = string.IsNullOrWhiteSpace(query.Categoria) ||
                        string.Equals(query.Categoria.Trim(), "Todas", StringComparison.OrdinalIgnoreCase)
            ? null
            : query.Categoria.Trim();

        var productos = await _productoRepository.ListarAsync(
            busqueda,
            categoria,
            query.SoloBajoStock,
            cancellationToken);

        return productos.Select(producto => ProductoResponse.Desde(producto)).ToList();
    }
}
