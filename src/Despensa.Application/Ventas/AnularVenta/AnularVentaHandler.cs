using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using FluentValidation;

namespace Despensa.Application.Ventas.AnularVenta;

public sealed class AnularVentaHandler
{
    private readonly IVentaRepository _ventaRepository;
    private readonly IProductoRepository _productoRepository;
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly IMovimientoCajaRepository _movimientoCajaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AnularVentaCommand> _validator;

    public AnularVentaHandler(
        IVentaRepository ventaRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IMovimientoCajaRepository movimientoCajaRepository,
        IUnitOfWork unitOfWork,
        IValidator<AnularVentaCommand> validator)
    {
        _ventaRepository = ventaRepository;
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _movimientoCajaRepository = movimientoCajaRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<VentaResponse> HandleAsync(AnularVentaCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var venta = await _ventaRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Venta", command.Id);

        var productoIds = venta.Lineas.Select(linea => linea.ProductoId).Distinct().ToList();
        var productos = await _productoRepository.ObtenerPorIdsAsync(productoIds, cancellationToken);
        var productosPorId = productos.ToDictionary(producto => producto.Id);

        // Validar que todos los productos existan antes de reponer stock, para no dejar
        // modificaciones parciales si falta alguno.
        foreach (var linea in venta.Lineas)
        {
            if (!productosPorId.ContainsKey(linea.ProductoId))
            {
                throw new BusinessRuleException(
                    "venta_producto_no_encontrado",
                    $"El producto con identificador '{linea.ProductoId}' ya no existe; no se puede reponer el stock de la venta.");
            }
        }

        var fechaAnulacion = DateTime.UtcNow;
        venta.Anular(fechaAnulacion);

        foreach (var linea in venta.Lineas)
        {
            productosPorId[linea.ProductoId].ReponerStock(linea.Cantidad);
        }

        foreach (var linea in venta.Lineas)
        {
            await _movimientoStockRepository.AgregarAsync(
                MovimientoStock.Crear(
                    linea.ProductoId,
                    TipoMovimientoStock.Entrada,
                    linea.Cantidad,
                    "Anulación de venta",
                    venta.Id,
                    fechaAnulacion),
                cancellationToken);
        }

        await _movimientoCajaRepository.AgregarAsync(
            MovimientoCaja.Crear(
                venta.Id,
                TipoMovimientoCaja.Egreso,
                venta.MedioPago,
                venta.Total,
                "Anulación de venta",
                fechaAnulacion),
            cancellationToken);

        // La anulación, el reintegro de stock y los movimientos se guardan en un único
        // SaveChanges, que EF Core ejecuta dentro de una transacción atómica.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return VentaResponse.Desde(venta);
    }
}
