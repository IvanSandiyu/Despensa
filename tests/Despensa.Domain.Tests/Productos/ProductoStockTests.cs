using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Tests.Productos;

public class ProductoStockTests
{
    private static Producto CrearProducto(decimal stockInicial = 10m)
    {
        return Producto.Crear(
            "Yerba mate Playadito 1 kg",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            stockInicial,
            2m);
    }

    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        return excepcion;
    }

    [Fact]
    public void DescontarStock_ConCantidadValida_ReduceStockYActualizaFecha()
    {
        var producto = CrearProducto(stockInicial: 10m);
        var antes = DateTime.UtcNow;

        producto.DescontarStock(2.5m);
        var despues = DateTime.UtcNow;

        Assert.Equal(7.5m, producto.StockActual);
        Assert.InRange(producto.FechaActualizacionUtc, antes, despues);
        Assert.True(producto.Activo);
    }

    [Fact]
    public void DescontarStock_MasQueElDisponible_LanzaExcepcionYNoModificaStock()
    {
        var producto = CrearProducto(stockInicial: 2m);

        var excepcion = AssertBusinessRule(
            () => producto.DescontarStock(2.001m),
            "producto_stock_insuficiente");

        Assert.Contains("Disponible", excepcion.Message);
        Assert.Equal(2m, producto.StockActual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void DescontarStock_ConCantidadInvalida_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        var producto = CrearProducto(stockInicial: 10m);

        AssertBusinessRule(
            () => producto.DescontarStock(cantidad),
            "producto_cantidad_invalida");

        Assert.Equal(10m, producto.StockActual);
    }

    [Fact]
    public void ReponerStock_ConCantidadValida_AumentaStockYActualizaFecha()
    {
        var producto = CrearProducto(stockInicial: 10m);
        var antes = DateTime.UtcNow;

        producto.ReponerStock(2.5m);
        var despues = DateTime.UtcNow;

        Assert.Equal(12.5m, producto.StockActual);
        Assert.InRange(producto.FechaActualizacionUtc, antes, despues);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void ReponerStock_ConCantidadInvalida_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        var producto = CrearProducto(stockInicial: 10m);

        AssertBusinessRule(
            () => producto.ReponerStock(cantidad),
            "producto_cantidad_invalida");

        Assert.Equal(10m, producto.StockActual);
    }

    [Fact]
    public void AjustarStock_ConStockFinalValido_FijaElStockYActualizaFecha()
    {
        var producto = CrearProducto(stockInicial: 10m);
        var antes = DateTime.UtcNow;

        producto.AjustarStock(4.25m);
        var despues = DateTime.UtcNow;

        Assert.Equal(4.25m, producto.StockActual);
        Assert.InRange(producto.FechaActualizacionUtc, antes, despues);
    }

    [Fact]
    public void AjustarStock_ACero_EsValido()
    {
        var producto = CrearProducto(stockInicial: 10m);

        producto.AjustarStock(0m);

        Assert.Equal(0m, producto.StockActual);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void AjustarStock_ConValorInvalido_LanzaExcepcionYNoModificaStock(decimal nuevoStock)
    {
        var producto = CrearProducto(stockInicial: 10m);

        AssertBusinessRule(
            () => producto.AjustarStock(nuevoStock),
            "producto_cantidad_invalida");

        Assert.Equal(10m, producto.StockActual);
    }

    [Fact]
    public void ReponerStock_SuperandoElMaximo_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto(stockInicial: Producto.CantidadMaxima);

        AssertBusinessRule(
            () => producto.ReponerStock(1m),
            "producto_cantidad_invalida");

        Assert.Equal(Producto.CantidadMaxima, producto.StockActual);
    }
}
