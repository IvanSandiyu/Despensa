using Despensa.Application.Common.Interfaces;
using Despensa.Application.Ventas.ObtenerVentaPorId;
using Despensa.Application.Ventas.ObtenerVentas;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;
using NSubstitute;

namespace Despensa.Application.Tests.Ventas;

public class ConsultasVentaTests
{
    private readonly IVentaRepository _ventaRepository = Substitute.For<IVentaRepository>();

    private static Venta CrearVenta(string? cliente = null, MedioPago medioPago = MedioPago.Efectivo)
    {
        var producto = Producto.Crear(
            "Yerba mate Playadito 1 kg",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            24m,
            8m);
        var clienteFiado = medioPago == MedioPago.Fiado
            ? ClienteFiado.Crear(cliente ?? "María González")
            : null;

        return Venta.Crear(
            clienteFiado?.Nombre ?? cliente,
            medioPago,
            new[] { (producto, 2m) },
            clienteFiadoId: clienteFiado?.Id);
    }

    [Fact]
    public async Task ObtenerVentas_DevuelveElListadoMapeadoConLineas()
    {
        var ventas = new[] { CrearVenta(), CrearVenta("María González", MedioPago.Fiado) };
        _ventaRepository.ListarAsync(Arg.Any<CancellationToken>()).Returns(ventas);
        var handler = new ObtenerVentasHandler(_ventaRepository);

        var resultado = await handler.HandleAsync(new ObtenerVentasQuery());

        Assert.Equal(2, resultado.Count);
        Assert.Equal("Consumidor final", resultado[0].Cliente);
        Assert.Equal(MedioPago.Efectivo, resultado[0].MedioPago);
        Assert.Equal(EstadoVenta.Cobrada, resultado[0].Estado);
        Assert.Equal(10400m, resultado[0].Total);
        Assert.Equal(2m, resultado[0].CantidadItems);
        Assert.Single(resultado[0].Lineas);
        Assert.Equal(5200m, resultado[0].Lineas[0].PrecioUnitario);
        Assert.Equal("María González", resultado[1].Cliente);
        Assert.Equal(MedioPago.Fiado, resultado[1].MedioPago);
        await _ventaRepository.Received(1).ListarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerVentaPorId_Existente_DevuelveLaVenta()
    {
        var venta = CrearVenta();
        _ventaRepository.ObtenerPorIdAsync(venta.Id, Arg.Any<CancellationToken>()).Returns(venta);
        var handler = new ObtenerVentaPorIdHandler(_ventaRepository);

        var resultado = await handler.HandleAsync(new ObtenerVentaPorIdQuery(venta.Id));

        Assert.Equal(venta.Id, resultado.Id);
        Assert.Equal(venta.Total, resultado.Total);
        Assert.Equal(venta.Lineas.Count, resultado.Lineas.Count);
        Assert.Equal(venta.Lineas[0].ProductoId, resultado.Lineas[0].ProductoId);
    }

    [Fact]
    public async Task ObtenerVentaPorId_Inexistente_LanzaNotFoundException()
    {
        var id = Guid.NewGuid();
        _ventaRepository.ObtenerPorIdAsync(id, Arg.Any<CancellationToken>()).Returns((Venta?)null);
        var handler = new ObtenerVentaPorIdHandler(_ventaRepository);

        var excepcion = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new ObtenerVentaPorIdQuery(id)));

        Assert.Equal("not_found", excepcion.Code);
    }

    [Fact]
    public async Task ObtenerVentaPorId_ConIdVacio_LanzaErrorDeValidacion()
    {
        var handler = new ObtenerVentaPorIdHandler(_ventaRepository);

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.HandleAsync(new ObtenerVentaPorIdQuery(Guid.Empty)));

        Assert.Equal("validation_error", excepcion.Code);
        await _ventaRepository.DidNotReceive().ObtenerPorIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }
}
