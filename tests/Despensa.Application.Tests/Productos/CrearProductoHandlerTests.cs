using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.CrearProducto;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using NSubstitute;

namespace Despensa.Application.Tests.Productos;

public class CrearProductoHandlerTests
{
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IProveedorRepository _proveedorRepository = Substitute.For<IProveedorRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CrearProductoHandler _handler;

    public CrearProductoHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _handler = new CrearProductoHandler(
            _productoRepository,
            _proveedorRepository,
            _unitOfWork,
            new CrearProductoValidator());
    }

    private static CrearProductoCommand ComandoValido()
    {
        return new CrearProductoCommand(
            "Yerba mate Playadito 1 kg",
            "7790072000011",
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            24m,
            8m);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_GuardaYDevuelveElProducto()
    {
        _productoRepository
            .ExisteCodigoBarrasAsync("7790072000011", null, Arg.Any<CancellationToken>())
            .Returns(false);

        var resultado = await _handler.HandleAsync(ComandoValido());

        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Yerba mate Playadito 1 kg", resultado.Nombre);
        Assert.Equal("7790072000011", resultado.CodigoBarras);
        Assert.Equal("Almacén", resultado.Categoria);
        Assert.Equal(5200m, resultado.Precio);
        Assert.Equal(TipoVenta.Unidad, resultado.TipoVenta);
        Assert.Equal(24m, resultado.Stock);
        Assert.Equal(8m, resultado.StockMinimo);
        Assert.True(resultado.Activo);

        await _productoRepository.Received(1).AgregarAsync(
            Arg.Is<Producto>(producto =>
                producto.Id == resultado.Id &&
                producto.Nombre == "Yerba mate Playadito 1 kg" &&
                producto.CodigoBarras == "7790072000011" &&
                producto.PrecioVenta == 5200m &&
                producto.TipoVenta == TipoVenta.Unidad &&
                producto.StockActual == 24m &&
                producto.StockMinimo == 8m &&
                producto.Activo),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_SinCodigoDeBarras_NoVerificaDuplicadosYLoGuardaComoNulo()
    {
        var comando = ComandoValido() with { CodigoBarras = "   " };

        var resultado = await _handler.HandleAsync(comando);

        Assert.Null(resultado.CodigoBarras);
        await _productoRepository.DidNotReceive().ExisteCodigoBarrasAsync(
            Arg.Any<string>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
        await _productoRepository.Received(1).AgregarAsync(
            Arg.Is<Producto>(producto => producto.CodigoBarras == null),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_CodigoDeBarrasDuplicado_LanzaExcepcionDeNegocioYNoGuarda()
    {
        _productoRepository
            .ExisteCodigoBarrasAsync("7790072000011", null, Arg.Any<CancellationToken>())
            .Returns(true);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(ComandoValido()));

        Assert.Equal("producto_codigo_barras_duplicado", excepcion.Code);
        Assert.Contains("7790072000011", excepcion.Message);
        await _productoRepository.DidNotReceive().AgregarAsync(Arg.Any<Producto>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConPrecioCero_FallaLaValidacionYNoGuarda()
    {
        var comando = ComandoValido() with { Precio = 0m };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("precio", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _productoRepository.DidNotReceive().ExisteCodigoBarrasAsync(
            Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
        await _productoRepository.DidNotReceive().AgregarAsync(Arg.Any<Producto>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConNombreVacio_FallaLaValidacionYNoGuarda()
    {
        var comando = ComandoValido() with { Nombre = " " };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("nombre", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _productoRepository.DidNotReceive().AgregarAsync(Arg.Any<Producto>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConStockInicialNegativo_FallaLaValidacion()
    {
        var comando = ComandoValido() with { StockInicial = -1m };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("stock inicial", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConPrecioDeMasDeDosDecimales_FallaLaValidacion()
    {
        var comando = ComandoValido() with { Precio = 10.999m };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        Assert.Contains("decimales", excepcion.Message, StringComparison.OrdinalIgnoreCase);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ConTipoDeVentaInvalido_FallaLaValidacion()
    {
        var comando = ComandoValido() with { TipoVenta = (TipoVenta)99 };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
