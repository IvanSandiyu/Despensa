using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using FluentValidation;

namespace Despensa.Application.Productos.CrearProducto;

public sealed class CrearProductoHandler
{
    private readonly IProductoRepository _productoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearProductoCommand> _validator;

    public CrearProductoHandler(
        IProductoRepository productoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearProductoCommand> validator)
    {
        _productoRepository = productoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProductoResponse> HandleAsync(CrearProductoCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var producto = Producto.Crear(
            command.Nombre,
            command.CodigoBarras,
            command.Categoria,
            command.Precio,
            command.TipoVenta,
            command.StockInicial,
            command.StockMinimo);

        if (producto.CodigoBarras is not null &&
            await _productoRepository.ExisteCodigoBarrasAsync(producto.CodigoBarras, null, cancellationToken))
        {
            throw new BusinessRuleException(
                "producto_codigo_barras_duplicado",
                $"Ya existe un producto con el código de barras '{producto.CodigoBarras}'.");
        }

        await _productoRepository.AgregarAsync(producto, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductoResponse.Desde(producto);
    }
}
