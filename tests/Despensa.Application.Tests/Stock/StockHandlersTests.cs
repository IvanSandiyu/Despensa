using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;
using Despensa.Application.Reportes.ObtenerResumenNegocio;
using Despensa.Application.Stock;
using Despensa.Application.Stock.ObtenerMovimientosStock;
using Despensa.Application.Stock.ObtenerResumenStock;
using Despensa.Application.Stock.RegistrarAjusteStock;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using NSubstitute;

namespace Despensa.Application.Tests.Stock;

public class StockHandlersTests
{
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IMovimientoStockRepository _movimientoStockRepository = Substitute.For<IMovimientoStockRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static Producto CrearProducto(decimal stockInicial = 10m, bool activo = true)
    {
        var producto = Producto.Crear(
            "Yerba mate Playadito 1 kg",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            stockInicial,
            2m);

        if (!activo)
        {
            producto.Desactivar();
        }

        return producto;
    }

    private RegistrarAjusteStockHandler CrearHandlerAjuste()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _movimientoStockRepository
            .AgregarAsync(Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        return new RegistrarAjusteStockHandler(
            _productoRepository,
            _movimientoStockRepository,
            _unitOfWork,
            new RegistrarAjusteStockValidator());
    }

    [Fact]
    public async Task RegistrarAjuste_Entrada_AumentaStockYGuardaMovimientoEntrada()
    {
        var producto = CrearProducto(10m);
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        MovimientoStock? guardado = null;
        _movimientoStockRepository
            .AgregarAsync(Arg.Do<MovimientoStock>(movimiento => guardado = movimiento), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var handler = CrearHandlerAjuste();

        var resultado = await handler.HandleAsync(new RegistrarAjusteStockCommand(
            producto.Id,
            TipoAjusteStock.Entrada,
            2.5m,
            "  Reposición de proveedor  "));

        Assert.Equal(12.5m, producto.StockActual);
        Assert.NotNull(guardado);
        Assert.Equal(TipoMovimientoStock.Entrada, guardado!.Tipo);
        Assert.Equal(2.5m, guardado.Cantidad);
        Assert.Equal("Reposición de proveedor", guardado.Motivo);
        Assert.Equal("Entrada", resultado.Tipo);
        Assert.Equal("Manual", resultado.Origen);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TipoAjusteStock.Salida, TipoMovimientoStock.Salida, "Salida")]
    [InlineData(TipoAjusteStock.Merma, TipoMovimientoStock.Merma, "Merma")]
    public async Task RegistrarAjuste_SalidaOMerma_DescuentaStockYGuardaTipoCorrespondiente(
        TipoAjusteStock tipoAjuste,
        TipoMovimientoStock tipoEsperado,
        string tipoRespuesta)
    {
        var producto = CrearProducto(10m);
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        var handler = CrearHandlerAjuste();

        var resultado = await handler.HandleAsync(new RegistrarAjusteStockCommand(
            producto.Id,
            tipoAjuste,
            1.25m));

        Assert.Equal(8.75m, producto.StockActual);
        Assert.Equal(tipoRespuesta, resultado.Tipo);
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.Tipo == tipoEsperado &&
                movimiento.Cantidad == 1.25m &&
                movimiento.Motivo.Length > 0),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7.5)]
    public async Task RegistrarAjuste_Conteo_FijaStockFinalYGuardaMovimientoAjuste(decimal nuevoStock)
    {
        var producto = CrearProducto(10m);
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        var handler = CrearHandlerAjuste();

        var resultado = await handler.HandleAsync(new RegistrarAjusteStockCommand(
            producto.Id,
            TipoAjusteStock.Conteo,
            nuevoStock,
            "Conteo físico"));

        Assert.Equal(nuevoStock, producto.StockActual);
        Assert.Equal("Conteo", resultado.Tipo);
        Assert.Equal(nuevoStock, resultado.Cantidad);
        await _movimientoStockRepository.Received(1).AgregarAsync(
            Arg.Is<MovimientoStock>(movimiento =>
                movimiento.Tipo == TipoMovimientoStock.Ajuste &&
                movimiento.Cantidad == nuevoStock &&
                movimiento.Motivo == "Conteo físico"),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegistrarAjuste_ProductoInactivo_LanzaErrorYNoGuarda()
    {
        var producto = CrearProducto(10m, activo: false);
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        var handler = CrearHandlerAjuste();

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RegistrarAjusteStockCommand(producto.Id, TipoAjusteStock.Entrada, 1m)));

        Assert.Equal("stock_producto_inactivo", excepcion.Code);
        Assert.Equal(10m, producto.StockActual);
        await _movimientoStockRepository.DidNotReceive().AgregarAsync(
            Arg.Any<MovimientoStock>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TipoAjusteStock.Salida, 0)]
    [InlineData(TipoAjusteStock.Entrada, -1)]
    [InlineData(TipoAjusteStock.Conteo, -0.5)]
    [InlineData(TipoAjusteStock.Merma, 1.2345)]
    public async Task RegistrarAjuste_DatosInvalidos_LanzaErrorDeValidacion(
        TipoAjusteStock tipo,
        decimal cantidad)
    {
        var handler = CrearHandlerAjuste();

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RegistrarAjusteStockCommand(Guid.NewGuid(), tipo, cantidad)));

        Assert.Equal("validation_error", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegistrarAjuste_SalidaMayorAlStock_LanzaErrorYNoGuarda()
    {
        var producto = CrearProducto(2m);
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        var handler = CrearHandlerAjuste();

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RegistrarAjusteStockCommand(producto.Id, TipoAjusteStock.Salida, 3m)));

        Assert.Equal("producto_stock_insuficiente", excepcion.Code);
        Assert.Equal(2m, producto.StockActual);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerMovimientos_MapeaFiltroConteoYDevuelvePagina()
    {
        var productoId = Guid.NewGuid();
        var movimientoId = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);
        _movimientoStockRepository
            .ListarAsync(null, TipoMovimientoStock.Ajuste, 2, 10, Arg.Any<CancellationToken>())
            .Returns(new[]
            {
                new MovimientoStockListado(
                    movimientoId,
                    fecha,
                    productoId,
                    "Yerba",
                    TipoMovimientoStock.Ajuste,
                    8m,
                    "Conteo físico",
                    null,
                    null)
            });
        _movimientoStockRepository
            .ContarAsync(null, TipoMovimientoStock.Ajuste, Arg.Any<CancellationToken>())
            .Returns(21);
        var handler = new ObtenerMovimientosStockHandler(_movimientoStockRepository);

        var resultado = await handler.HandleAsync(new ObtenerMovimientosStockQuery(
            Busqueda: "  ",
            Tipo: "conteo",
            Pagina: 2,
            TamanoPagina: 10));

        Assert.Equal(21, resultado.Total);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(10, resultado.TamanoPagina);
        Assert.Equal(3, resultado.TotalPaginas);
        var item = Assert.Single(resultado.Items);
        Assert.Equal(movimientoId, item.Id);
        Assert.Equal("Conteo", item.Tipo);
        Assert.Equal("Manual", item.Origen);
        Assert.Equal(8m, item.Cantidad);
    }

    [Fact]
    public async Task ObtenerResumenStock_UsaDiaLocalArgentino()
    {
        // 2026-12-23 01:30 UTC = 2026-12-22 22:30 en Argentina.
        var ahoraUtc = new DateTime(2026, 12, 23, 1, 30, 0, DateTimeKind.Utc);
        var repositorio = Substitute.For<IMovimientoStockRepository>();
        repositorio
            .ObtenerResumenHoyAsync(
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(new ResumenStockHoy(4, 12m, 3m));
        var handler = new ObtenerResumenStockHandler(repositorio, new HoraFija(ahoraUtc));

        var resultado = await handler.HandleAsync();

        Assert.Equal(4, resultado.MovimientosHoy);
        Assert.Equal(12m, resultado.EntradasHoy);
        Assert.Equal(3m, resultado.SalidasHoy);
        await repositorio.Received(1).ObtenerResumenHoyAsync(
            new DateTime(2026, 12, 22, 3, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerResumenNegocio_CalculaRangosEnHoraLocalYConLotesAcotados()
    {
        var ahoraUtc = new DateTime(2026, 12, 23, 1, 30, 0, DateTimeKind.Utc);
        var repositorio = Substitute.For<IResumenNegocioRepository>();
        repositorio
            .ObtenerVentasAsync(
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(new VentasResumenResponse(1, 100m, 100m, 1, 100m, 1, 100m, 100m, 0));
        repositorio
            .ObtenerInventarioAsync(Arg.Any<CancellationToken>())
            .Returns(new InventarioResumenResponse(10, 1, 2, 0, 500m, 300m, 200m));
        repositorio
            .ObtenerFiadoAsync(Arg.Any<CancellationToken>())
            .Returns(new FiadoResumenResponse(3, 1, 250m));
        repositorio
            .ObtenerVentasPorMedioPagoAsync(Arg.Any<CancellationToken>())
            .Returns(new[] { new VentaMedioPagoResumenResponse("Efectivo", 1, 100m) });
        repositorio
            .ObtenerVentasDiariasAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new[] { new VentaDiariaResumenResponse(new DateOnly(2026, 12, 22), 1, 100m) });
        repositorio
            .ObtenerProductosMasVendidosAsync(5, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ProductoVendidoResumenResponse>());
        repositorio
            .ObtenerProductosBajoStockAsync(8, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ProductoBajoStockResumenResponse>());
        repositorio
            .ObtenerVentasRecientesAsync(8, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<VentaRecienteResumenResponse>());
        var handler = new ObtenerResumenNegocioHandler(repositorio, new HoraFija(ahoraUtc));

        var resultado = await handler.HandleAsync();

        Assert.Equal(ahoraUtc, resultado.GeneradoUtc);
        var inicioHoyUtc = new DateTime(2026, 12, 22, 3, 0, 0, DateTimeKind.Utc);
        var finHoyUtc = new DateTime(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc);
        var inicioSemanaUtc = new DateTime(2026, 12, 16, 3, 0, 0, DateTimeKind.Utc);
        var inicioMesUtc = new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);

        await repositorio.Received(1).ObtenerVentasAsync(
            inicioHoyUtc,
            finHoyUtc,
            inicioSemanaUtc,
            inicioMesUtc,
            Arg.Any<CancellationToken>());
        await repositorio.Received(1).ObtenerVentasDiariasAsync(
            inicioSemanaUtc,
            finHoyUtc,
            Arg.Any<CancellationToken>());
        await repositorio.Received(1).ObtenerProductosMasVendidosAsync(5, Arg.Any<CancellationToken>());
        await repositorio.Received(1).ObtenerProductosBajoStockAsync(8, Arg.Any<CancellationToken>());
        await repositorio.Received(1).ObtenerVentasRecientesAsync(8, Arg.Any<CancellationToken>());

        Assert.Equal(7, resultado.VentasUltimos7Dias.Count);
        Assert.Equal(new DateOnly(2026, 12, 16), resultado.VentasUltimos7Dias[0].Fecha);
        var hoy = resultado.VentasUltimos7Dias[^1];
        Assert.Equal(new DateOnly(2026, 12, 22), hoy.Fecha);
        Assert.Equal(1, hoy.Cantidad);
        Assert.Equal(100m, hoy.Total);
    }

    private sealed class HoraFija : TimeProvider
    {
        private readonly DateTimeOffset _ahora;

        public HoraFija(DateTime ahoraUtc)
        {
            _ahora = new DateTimeOffset(DateTime.SpecifyKind(ahoraUtc, DateTimeKind.Utc));
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _ahora;
        }
    }
}
