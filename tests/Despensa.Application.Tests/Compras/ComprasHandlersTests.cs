using Despensa.Application.Common.Interfaces;
using Despensa.Application.Compras.CrearCompra;
using Despensa.Application.Compras.ObtenerCompraPorId;
using Despensa.Application.Compras.ObtenerCompras;
using Despensa.Application.Compras.RecibirCompra;
using Despensa.Domain.Common;
using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using Despensa.Domain.Proveedores;
using Despensa.Domain.Stock;
using NSubstitute;

namespace Despensa.Application.Tests.Compras;

public class ComprasHandlersTests
{
    private readonly ICompraRepository _compraRepository = Substitute.For<ICompraRepository>();
    private readonly IProveedorRepository _proveedorRepository = Substitute.For<IProveedorRepository>();
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IMovimientoStockRepository _movimientoStockRepository = Substitute.For<IMovimientoStockRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public ComprasHandlersTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
    }

    private static Producto CrearProducto(
        string nombre = "Yerba mate Playadito 1 kg",
        decimal precio = 5200m,
        TipoVenta tipoVenta = TipoVenta.Unidad,
        decimal stock = 24m)
    {
        return Producto.Crear(nombre, null, "Almacén", precio, tipoVenta, stock, 0m);
    }

    private void ConfigurarProveedor(Proveedor proveedor)
    {
        _proveedorRepository
            .ObtenerPorIdAsync(proveedor.Id, Arg.Any<CancellationToken>())
            .Returns(proveedor);
    }

    private void ConfigurarProductos(params Producto[] productos)
    {
        _productoRepository
            .ObtenerPorIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(productos);
    }

    [Fact]
    public async Task CrearCompra_Pendiente_CalculaTotalYNoTocaStockNiRegistraMovimientos()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var yerba = CrearProducto(stock: 24m);
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.4m);
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(yerba, queso);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var resultado = await handler.HandleAsync(new CrearCompraCommand(
            proveedor.Id,
            "  Factura A 0001-00001234  ",
            new List<CrearCompraLinea>
            {
                new(yerba.Id, 10m, 4000m),
                new(queso.Id, 2.5m, 6500m)
            }));

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal(proveedor.Id, resultado.ProveedorId);
        Assert.Equal("Distribuidora Norte", resultado.ProveedorNombre);
        Assert.Equal("Factura A 0001-00001234", resultado.Comprobante);
        Assert.Equal(EstadoCompra.Pendiente, resultado.Estado);
        Assert.Equal(56250.00m, resultado.Total);
        Assert.Equal(12.5m, resultado.CantidadItems);
        Assert.Null(resultado.FechaRecepcionUtc);
        Assert.Equal(2, resultado.Lineas.Count);
        Assert.Equal(24m, yerba.StockActual);
        Assert.Equal(3.4m, queso.StockActual);

        await _compraRepository.Received(1).AgregarAsync(
            Arg.Is<Compra>(compra =>
                compra.Id == resultado.Id &&
                compra.ProveedorId == proveedor.Id &&
                compra.Estado == EstadoCompra.Pendiente &&
                compra.Total == 56250.00m &&
                compra.Lineas.Count == 2),
            Arg.Any<CancellationToken>());
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_RecibirAhora_IngresaStockYRegistraMovimientosEnUnSoloGuardado()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var yerba = CrearProducto(stock: 24m);
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(yerba);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var resultado = await handler.HandleAsync(new CrearCompraCommand(
            proveedor.Id,
            null,
            new List<CrearCompraLinea> { new(yerba.Id, 6m, 4000m) },
            RecibirAhora: true));

        Assert.Equal(EstadoCompra.Recibida, resultado.Estado);
        Assert.NotNull(resultado.FechaRecepcionUtc);
        Assert.Equal(24000m, resultado.Total);
        Assert.Equal(30m, yerba.StockActual);

        await _compraRepository.Received(1).AgregarAsync(
            Arg.Is<Compra>(compra =>
                compra.Id == resultado.Id &&
                compra.Estado == EstadoCompra.Recibida),
            Arg.Any<CancellationToken>());
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == yerba.Id &&
                movimiento.Tipo == TipoMovimientoStock.Entrada &&
                movimiento.Cantidad == 6m &&
                movimiento.Motivo == "Recepción de compra" &&
                movimiento.CompraId == resultado.Id &&
                movimiento.VentaId == null),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_RecibirAhora_ConCaja_IngresaStockEnUnidades()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var alfajor = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            0m,
            precioCosto: 500m,
            unidadesPorCaja: 24,
            gananciaPorcentaje: 30m);
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(alfajor);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var resultado = await handler.HandleAsync(new CrearCompraCommand(
            proveedor.Id,
            null,
            new List<CrearCompraLinea> { new(alfajor.Id, 2m, 1200m, EsCaja: true) },
            RecibirAhora: true));

        Assert.Equal(2400m, resultado.Total);
        Assert.Equal(48m, resultado.CantidadItems);
        Assert.Equal(48m, alfajor.StockActual);

        // Caja de 24 a $1200: costo unitario $50 y precio público $65 (30%).
        Assert.Equal(50m, alfajor.PrecioCosto);
        Assert.Equal(65m, alfajor.PrecioVenta);
        Assert.Equal(30m, alfajor.GananciaPorcentaje);

        var linea = Assert.Single(resultado.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(24, linea.UnidadesPorCaja);
        Assert.Equal(48m, linea.CantidadEnUnidades);

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == alfajor.Id &&
                movimiento.Cantidad == 48m &&
                movimiento.CompraId == resultado.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_RecibirAhora_CajaConUnidadesEnLinea_ActualizaProducto()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var alfajor = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            0m,
            precioCosto: 500m,
            gananciaPorcentaje: 30m);
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(alfajor);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var resultado = await handler.HandleAsync(new CrearCompraCommand(
            proveedor.Id,
            null,
            new List<CrearCompraLinea>
            {
                new(alfajor.Id, 2m, 1200m, EsCaja: true, UnidadesPorCaja: 24)
            },
            RecibirAhora: true));

        Assert.Equal(2400m, resultado.Total);
        Assert.Equal(48m, resultado.CantidadItems);
        Assert.Equal(48m, alfajor.StockActual);
        Assert.Equal(24, alfajor.UnidadesPorCaja);
        Assert.Equal(50m, alfajor.PrecioCosto);
        Assert.Equal(65m, alfajor.PrecioVenta);
        Assert.Equal(30m, alfajor.GananciaPorcentaje);

        var linea = Assert.Single(resultado.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(24, linea.UnidadesPorCaja);
        Assert.Equal(48m, linea.CantidadEnUnidades);

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == alfajor.Id &&
                movimiento.Cantidad == 48m &&
                movimiento.CompraId == resultado.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_ProductoPorPesoPorCaja_IngresaKilosYActualizaPreciosPorKg()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var queso = Producto.Crear(
            "Queso cremoso",
            null,
            "Fiambrería",
            8900m,
            TipoVenta.Peso,
            0m,
            0m,
            precioCosto: 6000m,
            unidadesPorCaja: 5000,
            gananciaPorcentaje: 30m);
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(queso);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        // Caja de 5000 g (5 kg) a $40.000: costo $8.000/kg y precio público $10.400/kg.
        var resultado = await handler.HandleAsync(new CrearCompraCommand(
            proveedor.Id,
            null,
            new List<CrearCompraLinea> { new(queso.Id, 2m, 40000m, EsCaja: true) },
            RecibirAhora: true));

        Assert.Equal(80000m, resultado.Total);
        Assert.Equal(10m, resultado.CantidadItems);
        Assert.Equal(10m, queso.StockActual);
        Assert.Equal(5000, queso.UnidadesPorCaja);
        Assert.Equal(8000m, queso.PrecioCosto);
        Assert.Equal(10400m, queso.PrecioVenta);
        Assert.Equal(30m, queso.GananciaPorcentaje);

        var linea = Assert.Single(resultado.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(TipoVenta.Peso, linea.TipoVenta);
        Assert.Equal(2m, linea.Cantidad);
        Assert.Equal(5000, linea.UnidadesPorCaja);
        Assert.Equal(10m, linea.CantidadEnUnidades);

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == queso.Id &&
                movimiento.Tipo == TipoMovimientoStock.Entrada &&
                movimiento.Cantidad == 10m &&
                movimiento.CompraId == resultado.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_ConProveedorInactivo_LanzaExcepcionYNoGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        proveedor.Desactivar();
        var producto = CrearProducto();
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(producto);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearCompraCommand(
                proveedor.Id,
                null,
                new List<CrearCompraLinea> { new(producto.Id, 1m, 100m) })));

        Assert.Equal("compra_proveedor_inactivo", excepcion.Code);
        Assert.Equal(24m, producto.StockActual);
        await _compraRepository.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_ConProveedorInexistente_LanzaExcepcionYNoGuarda()
    {
        var proveedorId = Guid.NewGuid();
        _proveedorRepository.ObtenerPorIdAsync(proveedorId, Arg.Any<CancellationToken>()).Returns((Proveedor?)null);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearCompraCommand(
                proveedorId,
                null,
                new List<CrearCompraLinea> { new(Guid.NewGuid(), 1m, 100m) })));

        Assert.Equal("compra_proveedor_no_encontrado", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdsAsync(
            Arg.Any<IEnumerable<Guid>>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_ConProductoInexistente_LanzaExcepcionYNoGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        ConfigurarProveedor(proveedor);
        ConfigurarProductos();
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearCompraCommand(
                proveedor.Id,
                null,
                new List<CrearCompraLinea> { new(Guid.NewGuid(), 1m, 100m) })));

        Assert.Equal("compra_producto_no_encontrado", excepcion.Code);
        await _compraRepository.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CrearCompra_SinLineasOFraccionEnUnidad_FallaLaValidacionYNoGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var producto = CrearProducto();
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(producto);
        var handler = new CrearCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new CrearCompraValidator());

        var sinLineas = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearCompraCommand(proveedor.Id, null, new List<CrearCompraLinea>())));
        Assert.Equal("validation_error", sinLineas.Code);

        var fraccion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new CrearCompraCommand(
                proveedor.Id,
                null,
                new List<CrearCompraLinea> { new(producto.Id, 1.5m, 100m) })));
        Assert.Equal("compra_cantidad_invalida", fraccion.Code);

        await _compraRepository.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecibirCompra_Pendiente_IngresaStockYRegistraMovimientosEnUnSoloGuardado()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var yerba = CrearProducto(stock: 24m);
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.4m);
        var compra = Compra.Crear(
            proveedor.Id,
            "Factura A",
            new[] { (yerba, 10m, 4000m), (queso, 2.5m, 6500m) });
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(yerba, queso);
        _compraRepository.ObtenerPorIdAsync(compra.Id, Arg.Any<CancellationToken>()).Returns(compra);
        var handler = new RecibirCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new RecibirCompraValidator());

        var resultado = await handler.HandleAsync(new RecibirCompraCommand(compra.Id));

        Assert.Equal(EstadoCompra.Recibida, resultado.Estado);
        Assert.NotNull(resultado.FechaRecepcionUtc);
        Assert.Equal("Distribuidora Norte", resultado.ProveedorNombre);
        Assert.Equal(34m, yerba.StockActual);
        Assert.Equal(5.9m, queso.StockActual);

        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == yerba.Id &&
                movimiento.Tipo == TipoMovimientoStock.Entrada &&
                movimiento.Cantidad == 10m &&
                movimiento.CompraId == compra.Id),
            Arg.Any<CancellationToken>());
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.ProductoId == queso.Id &&
                movimiento.Tipo == TipoMovimientoStock.Entrada &&
                movimiento.Cantidad == 2.5m &&
                movimiento.CompraId == compra.Id),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecibirCompra_YaRecibida_LanzaExcepcionYNoModificaStock()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var producto = CrearProducto(stock: 24m);
        var compra = Compra.Crear(proveedor.Id, null, new[] { (producto, 5m, 4000m) });
        compra.Recibir();
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(producto);
        _compraRepository.ObtenerPorIdAsync(compra.Id, Arg.Any<CancellationToken>()).Returns(compra);
        var handler = new RecibirCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new RecibirCompraValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RecibirCompraCommand(compra.Id)));

        Assert.Equal("compra_ya_recibida", excepcion.Code);
        Assert.Equal(24m, producto.StockActual);
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecibirCompra_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _compraRepository.ObtenerPorIdAsync(id, Arg.Any<CancellationToken>()).Returns((Compra?)null);
        var handler = new RecibirCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new RecibirCompraValidator());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(new RecibirCompraCommand(id)));
    }

    [Fact]
    public async Task RecibirCompra_SiFaltaUnProducto_NoModificaElStockNiGuarda()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var yerba = CrearProducto(stock: 24m);
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.4m);
        var compra = Compra.Crear(proveedor.Id, null, new[] { (yerba, 5m, 4000m), (queso, 1m, 6500m) });
        ConfigurarProveedor(proveedor);
        ConfigurarProductos(yerba);
        _compraRepository.ObtenerPorIdAsync(compra.Id, Arg.Any<CancellationToken>()).Returns(compra);
        var handler = new RecibirCompraHandler(
            _compraRepository,
            _proveedorRepository,
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new RecibirCompraValidator());

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RecibirCompraCommand(compra.Id)));

        Assert.Equal("compra_producto_no_encontrado", excepcion.Code);
        Assert.Equal(EstadoCompra.Pendiente, compra.Estado);
        Assert.Equal(24m, yerba.StockActual);
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerComprasYPorId_MapeanProveedorYLineas()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");
        var producto = CrearProducto();
        var compra = Compra.Crear(proveedor.Id, "Factura A", new[] { (producto, 2m, 4000m) });
        _compraRepository.ListarAsync(Arg.Any<CancellationToken>()).Returns(new[] { compra });
        _proveedorRepository.ListarAsync(Arg.Any<CancellationToken>()).Returns(new[] { proveedor });
        _compraRepository.ObtenerPorIdAsync(compra.Id, Arg.Any<CancellationToken>()).Returns(compra);
        ConfigurarProveedor(proveedor);

        var listadoHandler = new ObtenerComprasHandler(_compraRepository, _proveedorRepository);
        var listado = await listadoHandler.HandleAsync(new ObtenerComprasQuery());
        var item = Assert.Single(listado);
        Assert.Equal("Distribuidora Norte", item.ProveedorNombre);
        Assert.Equal(8000m, item.Total);
        Assert.Single(item.Lineas);

        var porIdHandler = new ObtenerCompraPorIdHandler(_compraRepository, _proveedorRepository);
        var detalle = await porIdHandler.HandleAsync(new ObtenerCompraPorIdQuery(compra.Id));
        Assert.Equal(compra.Id, detalle.Id);
        Assert.Equal("Factura A", detalle.Comprobante);
        Assert.Equal(producto.Id, Assert.Single(detalle.Lineas).ProductoId);

        var idInexistente = Guid.NewGuid();
        _compraRepository.ObtenerPorIdAsync(idInexistente, Arg.Any<CancellationToken>()).Returns((Compra?)null);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            porIdHandler.HandleAsync(new ObtenerCompraPorIdQuery(idInexistente)));

        var excepcionVacio = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            porIdHandler.HandleAsync(new ObtenerCompraPorIdQuery(Guid.Empty)));
        Assert.Equal("validation_error", excepcionVacio.Code);
    }
}
