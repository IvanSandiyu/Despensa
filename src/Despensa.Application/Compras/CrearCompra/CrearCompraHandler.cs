using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using FluentValidation;

namespace Despensa.Application.Compras.CrearCompra;

public sealed class CrearCompraHandler
{
    private readonly ICompraRepository _compraRepository;
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IProductoRepository _productoRepository;
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearCompraCommand> _validator;

    public CrearCompraHandler(
        ICompraRepository compraRepository,
        IProveedorRepository proveedorRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearCompraCommand> validator)
    {
        _compraRepository = compraRepository;
        _proveedorRepository = proveedorRepository;
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CompraResponse> HandleAsync(
        CrearCompraCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var proveedor = await _proveedorRepository.ObtenerPorIdAsync(command.ProveedorId, cancellationToken)
            ?? throw new BusinessRuleException(
                "compra_proveedor_no_encontrado",
                $"El proveedor con identificador '{command.ProveedorId}' no existe.");

        if (!proveedor.Activo)
        {
            throw new BusinessRuleException(
                "compra_proveedor_inactivo",
                $"El proveedor '{proveedor.Nombre}' está inactivo y no se pueden registrar compras.");
        }

        var productoIds = command.Lineas.Select(linea => linea.ProductoId).Distinct().ToList();
        var productos = await _productoRepository.ObtenerPorIdsAsync(productoIds, cancellationToken);
        var productosPorId = productos.ToDictionary(producto => producto.Id);

        var items = new List<(Producto Producto, decimal Cantidad, decimal PrecioUnitario)>(command.Lineas.Count);
        foreach (var linea in command.Lineas)
        {
            if (!productosPorId.TryGetValue(linea.ProductoId, out var producto))
            {
                throw new BusinessRuleException(
                    "compra_producto_no_encontrado",
                    $"El producto con identificador '{linea.ProductoId}' no existe.");
            }

            items.Add((producto, linea.Cantidad, linea.PrecioUnitario));
        }

        // El total, los subtotales y el nombre de cada producto se calculan del lado del servidor.
        var compra = Compra.Crear(proveedor.Id, command.Comprobante, items);

        if (command.RecibirAhora)
        {
            await RecepcionCompra.RecibirAsync(
                compra,
                productosPorId,
                _movimientoStockRepository,
                null,
                cancellationToken);
        }

        await _compraRepository.AgregarAsync(compra, cancellationToken);

        // Compra, posible ingreso de stock y movimientos se guardan en un único SaveChanges.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CompraResponse.Desde(compra, proveedor.Nombre);
    }
}
