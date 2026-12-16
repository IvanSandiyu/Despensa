using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using FluentValidation;

namespace Despensa.Application.Compras.RecibirCompra;

public sealed class RecibirCompraHandler
{
    private readonly ICompraRepository _compraRepository;
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IProductoRepository _productoRepository;
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RecibirCompraCommand> _validator;

    public RecibirCompraHandler(
        ICompraRepository compraRepository,
        IProveedorRepository proveedorRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IUnitOfWork unitOfWork,
        IValidator<RecibirCompraCommand> validator)
    {
        _compraRepository = compraRepository;
        _proveedorRepository = proveedorRepository;
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CompraResponse> HandleAsync(
        RecibirCompraCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var compra = await _compraRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Compra", command.Id);

        if (compra.Estado == EstadoCompra.Recibida)
        {
            throw new BusinessRuleException("compra_ya_recibida", "La compra ya fue recibida.");
        }

        var productoIds = compra.Lineas.Select(linea => linea.ProductoId).Distinct().ToList();
        var productos = await _productoRepository.ObtenerPorIdsAsync(productoIds, cancellationToken);
        var productosPorId = productos.ToDictionary(producto => producto.Id);

        await RecepcionCompra.RecibirAsync(
            compra,
            productosPorId,
            _movimientoStockRepository,
            null,
            cancellationToken);

        var proveedor = await _proveedorRepository.ObtenerPorIdAsync(compra.ProveedorId, cancellationToken);

        // El estado, la entrada de stock y los movimientos se guardan en un único SaveChanges.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CompraResponse.Desde(compra, proveedor?.Nombre ?? string.Empty);
    }
}
