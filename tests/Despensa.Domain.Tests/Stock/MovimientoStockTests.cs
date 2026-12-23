using Despensa.Domain.Common;
using Despensa.Domain.Stock;

namespace Despensa.Domain.Tests.Stock;

public class MovimientoStockTests
{
    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        return excepcion;
    }

    [Fact]
    public void Crear_ConDatosValidos_InicializaCampos()
    {
        var productoId = Guid.NewGuid();
        var ventaId = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

        var movimiento = MovimientoStock.Crear(
            productoId,
            TipoMovimientoStock.Salida,
            2.5m,
            "  Venta  ",
            ventaId,
            fecha);

        Assert.NotEqual(Guid.Empty, movimiento.Id);
        Assert.Equal(productoId, movimiento.ProductoId);
        Assert.Equal(TipoMovimientoStock.Salida, movimiento.Tipo);
        Assert.Equal(2.5m, movimiento.Cantidad);
        Assert.Equal("Venta", movimiento.Motivo);
        Assert.Equal(ventaId, movimiento.VentaId);
        Assert.Null(movimiento.CompraId);
        Assert.Equal(fecha, movimiento.FechaUtc);
    }

    [Fact]
    public void Crear_ConCompraAsociada_InicializaCompraIdSinVenta()
    {
        var productoId = Guid.NewGuid();
        var compraId = Guid.NewGuid();

        var movimiento = MovimientoStock.Crear(
            productoId,
            TipoMovimientoStock.Entrada,
            5m,
            "Recepción de compra",
            compraId: compraId);

        Assert.Equal(productoId, movimiento.ProductoId);
        Assert.Equal(TipoMovimientoStock.Entrada, movimiento.Tipo);
        Assert.Null(movimiento.VentaId);
        Assert.Equal(compraId, movimiento.CompraId);
    }

    [Fact]
    public void Crear_ConVentaYCompraALaVez_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(
                Guid.NewGuid(),
                TipoMovimientoStock.Entrada,
                1m,
                "Compra",
                ventaId: Guid.NewGuid(),
                compraId: Guid.NewGuid()),
            "stock_movimiento_invalido");
    }

    [Fact]
    public void Crear_ConCompraVacia_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(
                Guid.NewGuid(),
                TipoMovimientoStock.Entrada,
                1m,
                "Compra",
                compraId: Guid.Empty),
            "stock_movimiento_invalido");
    }

    [Fact]
    public void Crear_SinProducto_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.Empty, TipoMovimientoStock.Entrada, 1m, "Compra"),
            "stock_movimiento_invalido");
    }

    [Fact]
    public void Crear_ConTipoNoDefinido_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.NewGuid(), (TipoMovimientoStock)99, 1m, "Compra"),
            "stock_movimiento_invalido");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void Crear_ConCantidadInvalida_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.NewGuid(), TipoMovimientoStock.Salida, cantidad, "Venta"),
            "stock_cantidad_invalida");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinMotivo_LanzaExcepcionDeNegocio(string motivo)
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.NewGuid(), TipoMovimientoStock.Entrada, 1m, motivo),
            "stock_motivo_invalido");
    }

    [Fact]
    public void Crear_AjusteConStockFinalCero_EsValido()
    {
        var movimiento = MovimientoStock.Crear(
            Guid.NewGuid(),
            TipoMovimientoStock.Ajuste,
            0m,
            "Conteo físico");

        Assert.Equal(TipoMovimientoStock.Ajuste, movimiento.Tipo);
        Assert.Equal(0m, movimiento.Cantidad);
    }

    [Fact]
    public void Crear_AjusteConStockFinalNegativo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.NewGuid(), TipoMovimientoStock.Ajuste, -1m, "Conteo físico"),
            "stock_cantidad_invalida");
    }

    [Fact]
    public void Crear_ConMerma_EsValido()
    {
        var movimiento = MovimientoStock.Crear(
            Guid.NewGuid(),
            TipoMovimientoStock.Merma,
            1.5m,
            "Producto vencido");

        Assert.Equal(TipoMovimientoStock.Merma, movimiento.Tipo);
        Assert.Equal(1.5m, movimiento.Cantidad);
    }

    [Fact]
    public void Crear_ConMotivoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var motivo = new string('x', MovimientoStock.MotivoMaxLength + 1);

        AssertBusinessRule(
            () => MovimientoStock.Crear(Guid.NewGuid(), TipoMovimientoStock.Ajuste, 1m, motivo),
            "stock_motivo_invalido");
    }
}
