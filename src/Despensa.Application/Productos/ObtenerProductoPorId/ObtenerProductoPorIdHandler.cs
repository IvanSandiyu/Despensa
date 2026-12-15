using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;

namespace Despensa.Application.Productos.ObtenerProductoPorId;

public sealed class ObtenerProductoPorIdHandler
{
    private readonly IProductoRepository _productoRepository;

    public ObtenerProductoPorIdHandler(IProductoRepository productoRepository)
    {
        _productoRepository = productoRepository;
    }

    public async Task<ProductoResponse> HandleAsync(ObtenerProductoPorIdQuery query, CancellationToken cancellationToken = default)
    {
        if (query.Id == Guid.Empty)
        {
            throw new BusinessRuleException("validation_error", "El identificador del producto es obligatorio.");
        }

        var producto = await _productoRepository.ObtenerPorIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("Producto", query.Id);

        return ProductoResponse.Desde(producto);
    }
}
