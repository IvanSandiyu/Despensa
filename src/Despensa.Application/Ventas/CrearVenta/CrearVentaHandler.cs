using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using FluentValidation;

namespace Despensa.Application.Ventas.CrearVenta;

public sealed class CrearVentaHandler
{
    private readonly IVentaRepository _ventaRepository;
    private readonly IProductoRepository _productoRepository;
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly IMovimientoCajaRepository _movimientoCajaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearVentaCommand> _validator;

    public CrearVentaHandler(
        IVentaRepository ventaRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IMovimientoCajaRepository movimientoCajaRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearVentaCommand> validator)
    {
        _ventaRepository = ventaRepository;
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _movimientoCajaRepository = movimientoCajaRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<VentaResponse> HandleAsync(CrearVentaCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var productoIds = command.Lineas.Select(linea => linea.ProductoId).Distinct().ToList();
        var productos = await _productoRepository.ObtenerPorIdsAsync(productoIds, cancellationToken);
        var productosPorId = productos.ToDictionary(producto => producto.Id);

        var items = new List<(Producto Producto, decimal Cantidad)>(command.Lineas.Count);
        foreach (var linea in command.Lineas)
        {
            if (!productosPorId.TryGetValue(linea.ProductoId, out var producto))
            {
                throw new BusinessRuleException(
                    "venta_producto_no_encontrado",
                    $"El producto con identificador '{linea.ProductoId}' no existe.");
            }

            items.Add((producto, linea.Cantidad));
        }

        // El precio se toma del producto en este momento; el comando del cliente nunca lo envía.
        var venta = Venta.Crear(command.Cliente, command.MedioPago, items);

        await _ventaRepository.AgregarAsync(venta, cancellationToken);

        foreach (var linea in venta.Lineas)
        {
            await _movimientoStockRepository.AgregarAsync(
                MovimientoStock.Crear(
                    linea.ProductoId,
                    TipoMovimientoStock.Salida,
                    linea.Cantidad,
                    "Venta",
                    venta.Id,
                    venta.FechaUtc),
                cancellationToken);
        }

        await _movimientoCajaRepository.AgregarAsync(
            MovimientoCaja.Crear(
                venta.Id,
                TipoMovimientoCaja.Ingreso,
                venta.MedioPago,
                venta.Total,
                "Venta",
                venta.FechaUtc),
            cancellationToken);

        // Venta, descuento de stock y movimientos de stock/caja se guardan en un único
        // SaveChanges, que EF Core ejecuta dentro de una transacción atómica.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return VentaResponse.Desde(venta);
    }
}
