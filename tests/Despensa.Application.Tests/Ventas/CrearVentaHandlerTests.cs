using Despensa.Application.Common.Interfaces;
using Despensa.Application.Ventas.CrearVenta;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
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
    private readonly IClienteFiadoRepository _clienteFiadoRepository = Substitute.For<IClienteFiadoRepository>();
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository = Substitute.For<IMovimientoFiadoRepository>();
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
            _clienteFiadoRepository,
            _movimientoFiadoRepository,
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

        Assert.Equal(20m, yerba.StockActual);
        Assert.Equal(1.9m, queso.StockActual);

        await _ventaRepository.Received(1).AgregarAsync(Arg.Any<Venta>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_VentaDeFiambrePorGramos_GuardaCantidadEnKgYMovimientoDeSalida()
    {
        var jamon = CrearProducto("Jamón cocido", 12500m, TipoVenta.Peso, stock: 1.8m);
        ConfigurarProductos(jamon);

        // 250 g = 0,25 kg
        var resultado = await _handler.HandleAsync(new CrearVentaCommand(
            null,
            MedioPago.Efectivo,
            new List<CrearVentaLinea> { new(jamon.Id, 0.25m) }));

        Assert.Equal(3125m, resultado.Total);
        Assert.Equal(1.55m, jamon.StockActual);
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == jamon.Id &&
                movimiento.Tipo == TipoMovimientoStock.Salida &&
                movimiento.Cantidad == 0.25m &&
                movimiento.Motivo == "Venta"),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_TomaElPrecioVigenteDelProducto_YNoElQueTeniaAlCargarElPanel()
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
    }

    [Fact]
    public async Task Crear_VentaFiadaConClienteRegistrado_SumaDeudaYRegistraMovimientosFiadoYCaja()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);
        var cliente = ClienteFiado.Crear("María González");
        _clienteFiadoRepository
            .ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>())
            .Returns(cliente);

        var resultado = await _handler.HandleAsync(new CrearVentaCommand(
            "nombre que llega del panel",
            MedioPago.Fiado,
            new List<CrearVentaLinea> { new(producto.Id, 1m) },
            cliente.Id));

        Assert.Equal("María González", resultado.Cliente);
        Assert.Equal(cliente.Id, resultado.ClienteFiadoId);
        Assert.Equal(MedioPago.Fiado, resultado.MedioPago);
        Assert.Equal(4m, producto.StockActual);
        Assert.Equal(5200m, cliente.Deuda);

        await _movimientoCajaRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoCaja>(movimiento =>
                movimiento.VentaId == resultado.Id &&
                movimiento.MedioPago == MedioPago.Fiado &&
                movimiento.Tipo == TipoMovimientoCaja.Ingreso &&
                movimiento.Monto == 5200m),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_VentaFiadaSinClienteRegistrado_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                "María González",
                MedioPago.Fiado,
                new List<CrearVentaLinea> { new(producto.Id, 1m) })));

        Assert.Equal("venta_cliente_fiado_requerido", excepcion.Code);
        Assert.Equal(5m, producto.StockActual);
    }

    [Fact]
    public async Task Crear_VentaFiadaConClienteInactivo_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);
        var cliente = ClienteFiado.Crear("María González");
        cliente.Desactivar();
        _clienteFiadoRepository.ObtenerPorIdAsync(cliente.Id, Arg.Any<CancellationToken>()).Returns(cliente);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Fiado,
                new List<CrearVentaLinea> { new(producto.Id, 1m) },
                cliente.Id)));

        Assert.Equal("venta_cliente_fiado_inactivo", excepcion.Code);
    }

    [Fact]
    public async Task Crear_VentaFiadaConClienteInexistente_LanzaExcepcionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);
        var clienteId = Guid.NewGuid();
        _clienteFiadoRepository.ObtenerPorIdAsync(clienteId, Arg.Any<CancellationToken>()).Returns((ClienteFiado?)null);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Fiado,
                new List<CrearVentaLinea> { new(producto.Id, 1m) },
                clienteId)));

        Assert.Equal("venta_cliente_fiado_no_encontrado", excepcion.Code);
    }

    [Fact]
    public async Task Crear_VentaNoFiadaConClienteFiadoId_FallaLaValidacionYNoGuarda()
    {
        var producto = CrearProducto(stock: 5m);
        ConfigurarProductos(producto);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(
            new CrearVentaCommand(
                null,
                MedioPago.Efectivo,
                new List<CrearVentaLinea> { new(producto.Id, 1m) },
                Guid.NewGuid())));

        Assert.Equal("validation_error", excepcion.Code);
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
    }
}
