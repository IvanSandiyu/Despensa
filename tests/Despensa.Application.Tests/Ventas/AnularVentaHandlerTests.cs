using Despensa.Application.Common.Interfaces;
using Despensa.Application.Ventas.AnularVenta;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using NSubstitute;

namespace Despensa.Application.Tests.Ventas;

public class AnularVentaHandlerTests
{
    private readonly IVentaRepository _ventaRepository = Substitute.For<IVentaRepository>();
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IMovimientoStockRepository _movimientoStockRepository = Substitute.For<IMovimientoStockRepository>();
    private readonly IMovimientoCajaRepository _movimientoCajaRepository = Substitute.For<IMovimientoCajaRepository>();
    private readonly IClienteFiadoRepository _clienteFiadoRepository = Substitute.For<IClienteFiadoRepository>();
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository = Substitute.For<IMovimientoFiadoRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AnularVentaHandler _handler;

    public AnularVentaHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _handler = new AnularVentaHandler(
            _ventaRepository,
            _productoRepository,
            _movimientoStockRepository,
            _movimientoCajaRepository,
            _clienteFiadoRepository,
            _movimientoFiadoRepository,
            _unitOfWork,
            new AnularVentaValidator());
    }

    private static (Venta Venta, Producto Producto, ClienteFiado? Cliente) CrearVenta(
        decimal cantidad = 2m,
        MedioPago medioPago = MedioPago.Efectivo)
    {
        var producto = Producto.Crear(
            "Yerba mate Playadito 1 kg",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            10m,
            2m);
        var cliente = medioPago == MedioPago.Fiado ? ClienteFiado.Crear("María González") : null;
        var venta = Venta.Crear(
            cliente?.Nombre,
            medioPago,
            new[] { (producto, cantidad) },
            clienteFiadoId: cliente?.Id);

        if (cliente is not null)
        {
            cliente.RegistrarDeuda(venta.Total, venta.FechaUtc);
        }

        return (venta, producto, cliente);
    }

    private void ConfigurarVenta(Venta venta, params Producto[] productos)
    {
        _ventaRepository
            .ObtenerPorIdAsync(venta.Id, Arg.Any<CancellationToken>())
            .Returns(venta);
        _productoRepository
            .ObtenerPorIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(productos);
    }

    private void ConfigurarCliente(ClienteFiado cliente)
    {
        _clienteFiadoRepository
            .ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>())
            .Returns(cliente);
    }

    [Fact]
    public async Task Anular_VentaCobrada_ReponeStockYRegistraMovimientosDeStockYCaja()
    {
        var (venta, producto, _) = CrearVenta(cantidad: 2m);
        Assert.Equal(8m, producto.StockActual);
        ConfigurarVenta(venta, producto);

        var resultado = await _handler.HandleAsync(new AnularVentaCommand(venta.Id));

        Assert.Equal(venta.Id, resultado.Id);
        Assert.Equal(EstadoVenta.Anulada, resultado.Estado);
        Assert.NotNull(resultado.FechaAnulacionUtc);
        Assert.Single(resultado.Lineas);
        Assert.Equal(10400m, resultado.Total);
        Assert.Equal(EstadoVenta.Anulada, venta.Estado);
        Assert.Equal(10m, producto.StockActual);

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == producto.Id &&
                movimiento.Tipo == TipoMovimientoStock.Entrada &&
                movimiento.Cantidad == 2m &&
                movimiento.Motivo == "Anulación de venta" &&
                movimiento.VentaId == venta.Id),
            Arg.Any<CancellationToken>());

        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.VentaId == venta.Id &&
                movimiento.Tipo == TipoMovimientoCaja.Egreso &&
                movimiento.MedioPago == MedioPago.Efectivo &&
                movimiento.Monto == 10400m &&
                movimiento.Concepto == "Anulación de venta"),
            Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_VentaConVariasLineas_ReponeStockDeTodasYRegistraUnaEntradaPorLinea()
    {
        var yerba = Producto.Crear("Yerba mate", null, "Almacén", 5200m, TipoVenta.Unidad, 10m, 0m);
        var queso = Producto.Crear("Queso cremoso", null, "Fiambrería", 8900m, TipoVenta.Peso, 3m, 0m);
        var venta = Venta.Crear(null, MedioPago.Tarjeta, new[] { (yerba, 3m), (queso, 1.25m) });
        ConfigurarVenta(venta, yerba, queso);

        var resultado = await _handler.HandleAsync(new AnularVentaCommand(venta.Id));

        Assert.Equal(EstadoVenta.Anulada, resultado.Estado);
        Assert.Equal(10m, yerba.StockActual);
        Assert.Equal(3m, queso.StockActual);
        await _movimientoStockRepository.Received(2).AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.Tipo == TipoMovimientoCaja.Egreso &&
                movimiento.MedioPago == MedioPago.Tarjeta &&
                movimiento.Monto == 26725.00m),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_VentaFiada_RevierteDeudaYRegistraEgresoYMovimientoFiado()
    {
        var (venta, producto, cliente) = CrearVenta(cantidad: 1m, medioPago: MedioPago.Fiado);
        Assert.NotNull(cliente);
        Assert.Equal(5200m, cliente!.Deuda);
        ConfigurarVenta(venta, producto);
        ConfigurarCliente(cliente);

        var resultado = await _handler.HandleAsync(new AnularVentaCommand(venta.Id));

        Assert.Equal(EstadoVenta.Anulada, resultado.Estado);
        Assert.Equal("María González", resultado.Cliente);
        Assert.Equal(cliente.Id, resultado.ClienteFiadoId);
        Assert.Equal(0m, cliente.Deuda);
        Assert.Equal(10m, producto.StockActual);

        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.VentaId == venta.Id &&
                movimiento.MedioPago == MedioPago.Fiado &&
                movimiento.Tipo == TipoMovimientoCaja.Egreso &&
                movimiento.Monto == 5200m),
            Arg.Any<CancellationToken>());

        await _movimientoFiadoRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoFiado>(movimiento =>
                movimiento.ClienteFiadoId == cliente.Id &&
                movimiento.VentaId == venta.Id &&
                movimiento.Tipo == TipoMovimientoFiado.AnulacionVenta &&
                movimiento.Monto == 5200m),
            Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_VentaFiadaConDeudaInsuficiente_LanzaExcepcionYNoModificaNada()
    {
        var (venta, producto, cliente) = CrearVenta(cantidad: 1m, medioPago: MedioPago.Fiado);
        Assert.NotNull(cliente);
        cliente!.RegistrarPago(4000m);
        Assert.Equal(1200m, cliente.Deuda);
        ConfigurarVenta(venta, producto);
        ConfigurarCliente(cliente);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new AnularVentaCommand(venta.Id)));

        Assert.Equal("fiado_saldo_insuficiente_anulacion", excepcion.Code);
        Assert.Equal(EstadoVenta.Cobrada, venta.Estado);
        Assert.Null(venta.FechaAnulacionUtc);
        Assert.Equal(9m, producto.StockActual);
        Assert.Equal(1200m, cliente.Deuda);

        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoCaja>(),
            Arg.Any<CancellationToken>());
        await _movimientoFiadoRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoFiado>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_VentaYaAnulada_LanzaExcepcionYNoDuplicaMovimientos()
    {
        var (venta, producto, _) = CrearVenta(cantidad: 2m);
        venta.Anular();
        ConfigurarVenta(venta, producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new AnularVentaCommand(venta.Id)));

        Assert.Equal("venta_ya_anulada", excepcion.Code);
        Assert.Equal(8m, producto.StockActual);
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoCaja>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_VentaInexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _ventaRepository
            .ObtenerPorIdAsync(id, Arg.Any<CancellationToken>())
            .Returns((Venta?)null);

        var excepcion = await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new AnularVentaCommand(id)));

        Assert.Equal("not_found", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdsAsync(
            Arg.Any<IEnumerable<Guid>>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_ConIdVacio_FallaLaValidacionYNoBuscaLaVenta()
    {
        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new AnularVentaCommand(Guid.Empty)));

        Assert.Equal("validation_error", excepcion.Code);
        await _ventaRepository.DidNotReceive().ObtenerPorIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anular_SiFaltaUnProducto_LanzaExcepcionYNoReponeStockNiGuarda()
    {
        var (venta, producto, _) = CrearVenta(cantidad: 2m);
        ConfigurarVenta(venta, Array.Empty<Producto>());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new AnularVentaCommand(venta.Id)));

        Assert.Equal("venta_producto_no_encontrado", excepcion.Code);
        Assert.Equal(EstadoVenta.Cobrada, venta.Estado);
        Assert.Null(venta.FechaAnulacionUtc);
        Assert.Equal(8m, producto.StockActual);
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoCaja>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
