using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.CambiarEstadoProducto;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using NSubstitute;

namespace Despensa.Application.Tests.Productos;

public class CambiarEstadoProductoHandlerTests
{
    private readonly IProductoRepository _productoRepository = Substitute.For<IProductoRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CambiarEstadoProductoHandler _handler;

    public CambiarEstadoProductoHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        _handler = new CambiarEstadoProductoHandler(
            _productoRepository,
            _unitOfWork,
            new CambiarEstadoProductoValidator());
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

    [Fact]
    public async Task CambiarEstado_Desactivar_MarcaElProductoComoInactivoYGuarda()
    {
        var producto = CrearProducto();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);

        var resultado = await _handler.HandleAsync(new CambiarEstadoProductoCommand(producto.Id, false));

        Assert.False(resultado.Activo);
        Assert.False(producto.Activo);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CambiarEstado_Activar_MarcaElProductoComoActivoYGuarda()
    {
        var producto = CrearProducto();
        producto.Desactivar();
        _productoRepository
            .ObtenerPorIdAsync(producto.Id, Arg.Any<CancellationToken>())
            .Returns(producto);

        var resultado = await _handler.HandleAsync(new CambiarEstadoProductoCommand(producto.Id, true));

        Assert.True(resultado.Activo);
        Assert.True(producto.Activo);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CambiarEstado_ProductoInexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _productoRepository
            .ObtenerPorIdAsync(id, Arg.Any<CancellationToken>())
            .Returns((Producto?)null);

        var excepcion = await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new CambiarEstadoProductoCommand(id, false)));

        Assert.Equal("not_found", excepcion.Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CambiarEstado_ConIdVacio_FallaLaValidacion()
    {
        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new CambiarEstadoProductoCommand(Guid.Empty, true)));

        Assert.Equal("validation_error", excepcion.Code);
        await _productoRepository.DidNotReceive().ObtenerPorIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
