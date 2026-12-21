using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Proveedores;
using FluentValidation;

namespace Despensa.Application.Productos.ActualizarProducto;

public sealed class ActualizarProductoHandler
{
    private readonly IProductoRepository _productoRepository;
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ActualizarProductoCommand> _validator;

    public ActualizarProductoHandler(
        IProductoRepository productoRepository,
        IProveedorRepository proveedorRepository,
        IUnitOfWork unitOfWork,
        IValidator<ActualizarProductoCommand> validator)
    {
        _productoRepository = productoRepository;
        _proveedorRepository = proveedorRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProductoResponse> HandleAsync(ActualizarProductoCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var producto = await _productoRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Producto", command.Id);

        var codigoNormalizado = string.IsNullOrWhiteSpace(command.CodigoBarras)
            ? null
            : command.CodigoBarras.Trim();

        if (codigoNormalizado is not null &&
            await _productoRepository.ExisteCodigoBarrasAsync(codigoNormalizado, producto.Id, cancellationToken))
        {
            throw new BusinessRuleException(
                "producto_codigo_barras_duplicado",
                $"Ya existe otro producto con el código de barras '{codigoNormalizado}'.");
        }

        Proveedor? proveedor = null;
        if (command.ProveedorId.HasValue)
        {
            proveedor = await _proveedorRepository.ObtenerPorIdAsync(command.ProveedorId.Value, cancellationToken);
            if (proveedor is null)
            {
                throw new BusinessRuleException(
                    "producto_proveedor_invalido",
                    "El proveedor seleccionado no existe.");
            }
        }

        producto.Actualizar(
            command.Nombre,
            codigoNormalizado,
            command.Categoria,
            command.Precio,
            command.TipoVenta,
            command.StockMinimo,
            command.PrecioCosto,
            command.ProveedorId,
            command.CodigoProveedor,
            command.UnidadesPorCaja,
            command.GananciaPorcentaje);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductoResponse.Desde(producto, proveedor?.Nombre);
    }
}
