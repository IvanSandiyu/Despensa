using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.ObtenerProductoPorId;
using Despensa.Application.Productos.ObtenerProductos;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using NSubstitute;

namespace Despensa.Application.Tests.Productos;

public class ConsultasProductoTests
{
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();

    private static Producto CrearProducto(string nombre = "Yerba mate Playadito 1 kg")
    {
        return Producto.Crear(nombre, "7790072000011", "Almacén", 5200m, TipoVenta.Unidad, 24m, 8m);
    }

    [Fact]
    public async Task ObtenerProductos_DevuelveElListadoMapeado()
    {
        var productos = new[] { CrearProducto("Yerba mate"), CrearProducto("Azúcar") };
        _productoRepository
            .ListarAsync(null, null, false, Arg.Any<CancellationToken>())
            .Returns(productos);
        var handler = new ObtenerProductosHandler(_productoRepository);

        var resultado = await handler.HandleAsync(new ObtenerProductosQuery());

        Assert.Equal(2, resultado.Count);
        Assert.Equal("Yerba mate", resultado[0].Nombre);
        Assert.Equal(5200m, resultado[0].Precio);
        Assert.Equal(24m, resultado[0].Stock);
        Assert.Equal("Azúcar", resultado[1].Nombre);
        await _productoRepository.Received(1).ListarAsync(null, null, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerProductos_NormalizaLosFiltros()
    {
        _productoRepository
            .ListarAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Producto>());
        var handler = new ObtenerProductosHandler(_productoRepository);

        await handler.HandleAsync(new ObtenerProductosQuery("  yerba  ", "  Almacén  ", true));
        await handler.HandleAsync(new ObtenerProductosQuery("   ", "TODAS", false));

        await _productoRepository.Received(1).ListarAsync("yerba", "Almacén", true, Arg.Any<CancellationToken>());
        await _productoRepository.Received(1).ListarAsync(null, null, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerProductos_Paginado_DevuelveTotalYPaginas()
    {
        var productos = new[] { CrearProducto("Yerba mate"), CrearProducto("Azúcar") };
        _productoRepository
            .ListarPaginadoAsync("yerba", "Almacén", true, 2, 5, Arg.Any<CancellationToken>())
            .Returns(productos);
        _productoRepository
            .ContarAsync("yerba", "Almacén", true, Arg.Any<CancellationToken>())
            .Returns(12);
        var handler = new ObtenerProductosHandler(_productoRepository);

        var resultado = await handler.HandlePaginadoAsync(
            new ObtenerProductosQuery("  yerba  ", "  Almacén  ", true),
            pagina: 2,
            tamanoPagina: 5);

        Assert.Equal(12, resultado.Total);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(5, resultado.TamanoPagina);
        Assert.Equal(3, resultado.TotalPaginas);
        Assert.Equal(2, resultado.Items.Count);
        Assert.Equal("Yerba mate", resultado.Items[0].Nombre);
        await _productoRepository.Received(1).ListarPaginadoAsync(
            "yerba",
            "Almacén",
            true,
            2,
            5,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerProductos_Paginado_NormalizaPaginaYTamano()
    {
        _productoRepository
            .ListarPaginadoAsync(null, null, false, 1, 100, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Producto>());
        _productoRepository
            .ContarAsync(null, null, false, Arg.Any<CancellationToken>())
            .Returns(0);
        var handler = new ObtenerProductosHandler(_productoRepository);

        var resultado = await handler.HandlePaginadoAsync(
            new ObtenerProductosQuery(),
            pagina: 0,
            tamanoPagina: 500);

        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(100, resultado.TamanoPagina);
        Assert.Equal(1, resultado.TotalPaginas);
        Assert.Empty(resultado.Items);
    }

    [Fact]
    public async Task ObtenerProductoPorId_Existente_DevuelveElProducto()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);
        var handler = new ObtenerProductoPorIdHandler(_productoRepository);

        var resultado = await handler.HandleAsync(new ObtenerProductoPorIdQuery(producto.Id));

        Assert.Equal(producto.Id, resultado.Id);
        Assert.Equal(producto.Nombre, resultado.Nombre);
        Assert.Equal(producto.CodigoBarras, resultado.CodigoBarras);
        Assert.Equal(5200m, resultado.Precio);
        Assert.Equal(TipoVenta.Unidad, resultado.TipoVenta);
        Assert.Equal(8m, resultado.StockMinimo);
        Assert.True(resultado.Activo);
    }

    [Fact]
    public async Task ObtenerProductoPorId_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _productoRepository
            .ObtenerPorIdAsync(id, Arg.Any<CancellationToken>())
            .Returns((Producto?)null);
        var handler = new ObtenerProductoPorIdHandler(_productoRepository);

        var excepcion = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new ObtenerProductoPorIdQuery(id)));

        Assert.Equal("not_found", excepcion.Code);
    }

    [Fact]
    public async Task ObtenerProductoPorId_ConIdVacio_LanzaErrorDeValidacion()
    {
        var handler = new ObtenerProductoPorIdHandler(_productoRepository);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.HandleAsync(new ObtenerProductoPorIdQuery(Guid.Empty)));

        Assert.Equal("validation_error", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
