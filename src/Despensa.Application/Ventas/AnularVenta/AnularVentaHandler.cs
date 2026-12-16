using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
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
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AnularVentaCommand> _validator;

    public AnularVentaHandler(
        IVentaRepository ventaRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IMovimientoCajaRepository movimientoCajaRepository,
        IClienteFiadoRepository clienteFiadoRepository,
        IMovimientoFiadoRepository movimientoFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<AnularVentaCommand> validator)
    {
        _ventaRepository = ventaRepository;
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _movimientoCajaRepository = movimientoCajaRepository;
        _clienteFiadoRepository = clienteFiadoRepository;
        _movimientoFiadoRepository = movimientoFiadoRepository;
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

        if (venta.Estado == EstadoVenta.Anulada)
        {
            throw new BusinessRuleException("venta_ya_anulada", "La venta ya está anulada.");
        }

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

        ClienteFiado? clienteFiado = null;
        if (venta.MedioPago == MedioPago.Fiado)
        {
            if (!venta.ClienteFiadoId.HasValue)
            {
                throw new BusinessRuleException(
                    "venta_cliente_fiado_no_encontrado",
                    "La venta fiada no tiene un cliente asociado; no se puede revertir la deuda.");
            }

            clienteFiado = await _clienteFiadoRepository.ObtenerPorIdAsync(
                    venta.ClienteFiadoId.Value,
                    cancellationToken)
                ?? throw new BusinessRuleException(
                    "venta_cliente_fiado_no_encontrado",
                    "El cliente de la venta fiada ya no existe; no se puede revertir la deuda.");

            // Se valida antes de anular y reponer stock para no dejar cambios parciales.
            clienteFiado.AsegurarSaldoParaAnulacion(venta.Total);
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

        if (clienteFiado is not null)
        {
            clienteFiado.RegistrarAnulacionDeuda(venta.Total, fechaAnulacion);
            await _movimientoFiadoRepository.AgregarAsync(
                MovimientoFiado.Crear(
                    clienteFiado.Id,
                    TipoMovimientoFiado.AnulacionVenta,
                    venta.Total,
                    venta.Id,
                    fechaAnulacion),
                cancellationToken);
        }

        // La anulación, el reintegro de stock, los movimientos y la reversión de la deuda
        // fiada se guardan en un único SaveChanges, dentro de una transacción atómica.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return VentaResponse.Desde(venta);
    }
}
