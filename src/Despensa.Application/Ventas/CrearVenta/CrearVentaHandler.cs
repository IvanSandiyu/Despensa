using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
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
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearVentaCommand> _validator;

    public CrearVentaHandler(
        IVentaRepository ventaRepository,
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IMovimientoCajaRepository movimientoCajaRepository,
        IClienteFiadoRepository clienteFiadoRepository,
        IMovimientoFiadoRepository movimientoFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearVentaCommand> validator)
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

    public async Task<VentaResponse> HandleAsync(CrearVentaCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        // Una venta fiada siempre requiere un cliente registrado en la cuenta corriente.
        ClienteFiado? clienteFiado = null;
        if (command.MedioPago == MedioPago.Fiado)
        {
            if (!command.ClienteFiadoId.HasValue || command.ClienteFiadoId == Guid.Empty)
            {
                throw new BusinessRuleException(
                    "venta_cliente_fiado_requerido",
                    "Para una venta fiada tenés que seleccionar un cliente registrado.");
            }

            clienteFiado = await _clienteFiadoRepository.ObtenerPorIdAsync(
                    command.ClienteFiadoId.Value,
                    cancellationToken)
                ?? throw new BusinessRuleException(
                    "venta_cliente_fiado_no_encontrado",
                    $"El cliente con identificador '{command.ClienteFiadoId}' no existe.");

            if (!clienteFiado.Activo)
            {
                throw new BusinessRuleException(
                    "venta_cliente_fiado_inactivo",
                    $"El cliente '{clienteFiado.Nombre}' está inactivo y no puede comprar fiado.");
            }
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

        // El precio y el nombre del cliente fiado se toman de los datos vigentes; el comando
        // del cliente nunca envía precios ni puede pisar el nombre del cliente registrado.
        var venta = Venta.Crear(
            clienteFiado?.Nombre ?? command.Cliente,
            command.MedioPago,
            items,
            clienteFiadoId: clienteFiado?.Id);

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

        if (clienteFiado is not null)
        {
            clienteFiado.RegistrarDeuda(venta.Total, venta.FechaUtc);
            await _movimientoFiadoRepository.AgregarAsync(
                MovimientoFiado.Crear(
                    clienteFiado.Id,
                    TipoMovimientoFiado.VentaFiada,
                    venta.Total,
                    venta.Id,
                    venta.FechaUtc),
                cancellationToken);
        }

        // Venta, descuento de stock, movimientos de stock/caja y deuda fiada se guardan en un
        // único SaveChanges, que EF Core ejecuta dentro de una transacción atómica.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return VentaResponse.Desde(venta);
    }
}
