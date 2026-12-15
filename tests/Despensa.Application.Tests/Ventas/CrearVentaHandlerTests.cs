using Despensa.Application.Common.Interfaces;
using Despensa.Application.Ventas.CrearVenta;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using NSubstitute;

namespace Despensa.Application.Tests.Ventas;

public class CrearVentaHandlerTests
{
    private readonly IVentaRepository _ventaRepository = Substitute.For<IVentaRepository>();
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IMovimientoStockRepository _movimientoStockRepository = Substitute.For<IMovimientoStockRepository>();
    private readonly IMovimientoCajaRepository _movimientoCajaRepository = Substitute.For<IMovimientoCajaRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CrearVentaHandler _handler;

    public CrearVentaHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _handler = new CrearVentaHandler(
            _ventaRepository,
            _productoRepository,
            _movimientoStockRepository,
            _movimientoCajaRepository,
            _unitOfWork,
            new CrearVentaValidator());
    }

    private void ConfigurarProductos(params Producto[] productos)
    {
        _productoRepository
            .ObtenerPorIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(productos);
    }

    private static Producto CrearProducto(
        string nombre = "Yerba mate Playadito 1 kg",
        decimal precio = 5200m,
        TipoVenta tipoVenta = TipoVenta.Unidad,
        decimal stock = 24m)
    {
        return Producto.Crear(nombre, null, "Almacén", precio, tipoVenta, stock, 0m);
    }

    [Fact]
    public async Task Crear_ConLineasValidas_DescuentaStockYRegistraVentaStockYCaja()
    {
        var yerba = CrearProducto(stock: 24m);
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, stock: 3.4m);
        ConfigurarProductos(yerba, queso);
        var comando = new CrearVentaCommand(
            null,
            MedioPago.Efectivo,
            new List<CrearVentaLinea>
            {
                new(yerba.Id, 4m),
                new(queso.Id, 1.5m)
            });

        var resultado = await _handler.HandleAsync(comando);

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Consumidor final", resultado.Cliente);
        Assert.Equal(MedioPago.Efectivo, resultado.MedioPago);
        Assert.Equal(EstadoVenta.Cobrada, resultado.Estado);
        Assert.Equal(34150.00m, resultado.Total);
        Assert.Equal(5.5m, resultado.CantidadItems);
        Assert.Equal(2, resultado.Lineas.Count);

        var lineaYerba = Assert.Single(resultado.Lineas, l => l.ProductoId == yerba.Id);
        Assert.Equal("Yerba mate Playadito 1 kg", lineaYerba.NombreProducto);
        Assert.Equal(TipoVenta.Unidad, lineaYerba.TipoVenta);
        Assert.Equal(5200m, lineaYerba.PrecioUnitario);
        Assert.Equal(4m, lineaYerba.Cantidad);
        Assert.Equal(20800m, lineaYerba.Subtotal);

        var lineaQueso = Assert.Single(resultado.Lineas, l => l.ProductoId == queso.Id);
        Assert.Equal("Queso cremoso", lineaQueso.NombreProducto);
        Assert.Equal(TipoVenta.Peso, lineaQueso.TipoVenta);
        Assert.Equal(8900m, lineaQueso.PrecioUnitario);
        Assert.Equal(1.5m, lineaQueso.Cantidad);
        Assert.Equal(13350m, lineaQueso.Subtotal);

        Assert.Equal(20m, yerba.StockActual);
        Assert.Equal(1.9m, queso.StockActual);

        await _ventaRepository.Received(1).AgregarAsync(
            Arg.Is<Venta>(venta =>
                venta.Id == resultado.Id &&
                venta.Cliente == "Consumidor final" &&
                venta.MedioPago == MedioPago.Efectivo &&
                venta.Estado == EstadoVenta.Cobrada &&
                venta.Total == 34150.00m &&
                venta.CantidadItems == 5.5m &&
                venta.Lineas.Count == 2),
            Arg.Any<CancellationToken>());

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == yerba.Id &&
                movimiento.Tipo == TipoMovimientoStock.Salida &&
                movimiento.Cantidad == 4m &&
                movimiento.VentaId == resultado.Id &&
                movimiento.Motivo == "Venta"),
            Arg.Any<CancellationToken>());
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == queso.Id &&
                movimiento.Tipo == TipoMovimientoStock.Salida &&
                movimiento.Cantidad == 1.5m &&
                movimiento.VentaId == resultado.Id &&
                movimiento.Motivo == "Venta"),
            Arg.Any<CancellationToken>());
        await _movimientoStockRepository.Received(2).AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());

        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.VentaId == resultado.Id &&
                movimiento.Tipo == TipoMovimientoCaja.Ingreso &&
                movimiento.MedioPago == MedioPago.Efectivo &&
                movimiento.Monto == 34150.00m &&
                movimiento.Concepto == "Venta"),
            Arg.Any<CancellationToken>());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_TomaElPrecioVigenteDelProducto_YNoElQueTeníaAlCargarElPanel()
    {
        var producto = CrearProducto(precio: 7900m, stock: 5m);
        ConfigurarProductos(producto);

        var resultado = await _handler.HandleAsync(new CrearVentaCommand(
            null,
            MedioPago.Tarjeta,
            new List<CrearVentaLinea> { new(producto.Id, 2m) }));

        var linea = Assert.Single(resultado.Lineas);
        Assert.Equal(7900m, linea.PrecioUnitario);
        Assert.Equal(15800m, linea.Subtotal);
        Assert.Equal(15800m, resultado.Total);
        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.MedioPago == MedioPago.Tarjeta &&
                movimiento.Tipo == TipoMovimientoCaja.Ingreso &&
                movimiento.Monto == 15800m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_VentaFiadaConCliente_GuardaClienteYMovimientoDeCajaFiado()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var resultado = await _handler.HandleAsync(new CrearVentaCommand(
            "  María González  ",
            MedioPago.Fiado,
            new List<CrearVentaLinea> { new(producto.Id, 1m) }));

        Assert.Equal("María González", resultado.Cliente);
        Assert.Equal(MedioPago.Fiado, resultado.MedioPago);
        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.MedioPago == MedioPago.Fiado &&
                movimiento.Tipo == TipoMovimientoCaja.Ingreso &&
                movimiento.Monto == 5200m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_VentaFiadaSinCliente_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                "   ",
                MedioPago.Fiado,
                new List<CrearVentaLinea> { new(producto.Id, 1m) })));

        Assert.Equal("venta_cliente_fiado_requerido", excepcion.Code);
        Assert.Equal(5m, producto.StockActual);
        await _ventaRepository.DidNotReceive().AgregarAsync(Arg.Any<Venta>(), Arg.Any<CancellationToken>());
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.DidNotReceive().AgregarAsync(Arg.Any<MovimientoCaja>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_SinStockSuficiente_LanzaExcepcionYNoGuardaNada()
    {
        var producto = CrearProducto(stock: 2m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, 3m) })));

        Assert.Equal("venta_stock_insuficiente", excepcion.Code);
        Assert.Contains("Yerba mate Playadito 1 kg", excepcion.Message);
        Assert.Equal(2m, producto.StockActual);
        await _ventaRepository.DidNotReceive().AgregarAsync(Arg.Any<Venta>(), Arg.Any<CancellationToken>());
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>());
        await _movimientoCajaRepository.DidNotReceive().AgregarAsync(Arg.Any<MovimientoCaja>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ProductoInexistente_LanzaExcepcionYNoGuarda()
    {
        ConfigurarProductos();

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(Guid.NewGuid(), 1m) })));

        Assert.Equal("venta_producto_no_encontrado", excepcion.Code);
        await _ventaRepository.DidNotReceive().AgregarAsync(Arg.Any<Venta>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ProductoInactivo_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        producto.Desactivar();
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, 1m) })));

        Assert.Equal("venta_producto_inactivo", excepcion.Code);
        Assert.Equal(5m, producto.StockActual);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ProductoPorUnidadConCantidadFraccionaria_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, 1.5m) })));

        Assert.Equal("venta_cantidad_invalida", excepcion.Code);
        Assert.Equal(5m, producto.StockActual);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_SinLineas_FallaLaValidacionYNoBuscaProductos()
    {
        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(null, MedioPago.Efectivo, new List<CrearVentaLinea>())));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("al menos un producto", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _productoRepository.DidNotReceive().ObtenerPorIdsAsync(
            Arg.Any<IEnumerable<Guid>>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(1.2345)]
    public async Task Crear_ConCantidadInvalida_FallaLaValidacionYNoGuarda(decimal cantidad)
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, cantidad) })));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("cantidad", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _productoRepository.DidNotReceive().ObtenerPorIdsAsync(
            Arg.Any<IEnumerable<Guid>>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConProductoDuplicado_FallaLaValidacionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, 1m), new(producto.Id, 2m) })));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("repetir", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConProductoIdVacio_FallaLaValidacionYNoGuarda()
    {
        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(Guid.Empty, 1m) })));

        Assert.Equal("validation_error", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConMedioDePagoInvalido_FallaLaValidacionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                (MedioPago)99,
                new List<CrearVentaLinea> { new(producto.Id, 1m) })));

        Assert.Equal("validation_error", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
