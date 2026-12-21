using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.ActualizarProducto;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using NSubstitute;

namespace Despensa.Application.Tests.Productos;

public class ActualizarProductoHandlerTests
{
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IProveedorRepository _proveedorRepository = Substitute.For<IProveedorRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ActualizarProductoHandler _handler;

    public ActualizarProductoHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _handler = new ActualizarProductoHandler(
            _productoRepository,
            _proveedorRepository,
            _unitOfWork,
            new ActualizarProductoValidator());
    }

    private static Producto CrearProducto()
    {
        return Producto.Crear(
            "Yerba mate Playadito 1 kg",
            "7790072000011",
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            24m,
            8m);
    }

    private static ActualizarProductoCommand ComandoValido(Guid id)
    {
        return new ActualizarProductoCommand(
            id,
            "Yerba mate Playadito 500 g",
            "7790072000099",
            "Almacén",
            2900.50m,
            TipoVenta.Peso,
            4.5m);
    }

    [Fact]
    public async Task Actualizar_ConDatosValidos_ModificaElProductoYNoTocaElStock()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        _productoRepository
            .ExisteCodigoBarrasAsync("7790072000099", producto.Id, Arg.Any<CancellationToken>())
            .Returns(false);

        var resultado = await _handler.HandleAsync(ComandoValido(producto.Id));

        Assert.Equal(producto.Id, resultado.Id);
        Assert.Equal("Yerba mate Playadito 500 g", resultado.Nombre);
        Assert.Equal("7790072000099", resultado.CodigoBarras);
        Assert.Equal(2900.50m, resultado.Precio);
        Assert.Equal(TipoVenta.Peso, resultado.TipoVenta);
        Assert.Equal(4.5m, resultado.StockMinimo);
        Assert.Equal(24m, resultado.Stock);
        Assert.Equal(24m, producto.StockActual);
        Assert.True(resultado.Activo);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_ManteniendoElMismoCodigoDeBarras_ExcluyeElPropioId()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        _productoRepository
            .ExisteCodigoBarrasAsync("7790072000011", producto.Id, Arg.Any<CancellationToken>())
            .Returns(false);

        var comando = ComandoValido(producto.Id) with { CodigoBarras = " 7790072000011 " };
        var resultado = await _handler.HandleAsync(comando);

        Assert.Equal("7790072000011", resultado.CodigoBarras);
        await _productoRepository.Received(1).ExisteCodigoBarrasAsync(
            "7790072000011",
            producto.Id,
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_CodigoDeBarrasDuplicado_LanzaExcepcionYNoModificaNiGuarda()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        _productoRepository
            .ExisteCodigoBarrasAsync("7790072000099", producto.Id, Arg.Any<CancellationToken>())
            .Returns(true);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(ComandoValido(producto.Id)));

        Assert.Equal("producto_codigo_barras_duplicado", excepcion.Code);
        Assert.Equal("Yerba mate Playadito 1 kg", producto.Nombre);
        Assert.Equal(5200m, producto.PrecioVenta);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_SinCodigoDeBarras_NoVerificaDuplicadosYLoDejaNulo()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);

        var comando = ComandoValido(producto.Id) with { CodigoBarras = "   " };
        var resultado = await _handler.HandleAsync(comando);

        Assert.Null(resultado.CodigoBarras);
        await _productoRepository.DidNotReceive().ExisteCodigoBarrasAsync(
            Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_ProductoInexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _productoRepository
            .ObtenerPorIdAsync(id, Arg.Any<CancellationToken>())
            .Returns((Producto?)null);

        var excepcion = await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(ComandoValido(id)));

        Assert.Equal("not_found", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_ConDatosInvalidos_FallaLaValidacionAntesDeBuscar()
    {
        var comando = ComandoValido(Guid.NewGuid()) with { Precio = 0m };

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_ConIdVacio_FallaLaValidacion()
    {
        var comando = ComandoValido(Guid.Empty);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(() => _handler.HandleAsync(comando));

        Assert.Equal("validation_error", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
