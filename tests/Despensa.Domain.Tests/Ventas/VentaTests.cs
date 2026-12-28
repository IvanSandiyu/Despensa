using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;

namespace Despensa.Domain.Tests.Ventas;

public class VentaTests
{
    private static Producto CrearProducto(
        string nombre = "Yerba mate Playadito 1 kg",
        decimal precio = 5200m,
        TipoVenta tipoVenta = TipoVenta.Unidad,
        decimal stock = 24m)
    {
        return Producto.Crear(nombre, null, "Almacén", precio, tipoVenta, stock, 0m);
    }

    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        return excepcion;
    }

    [Fact]
    public void Crear_ConLineasValidas_GuardaSnapshotCalculaTotalesYDescuentaStock()
    {
        var yerba = CrearProducto(stock: 24m);
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.4m);
        var antes = DateTime.UtcNow;

        var venta = Venta.Crear(
            null,
            MedioPago.Efectivo,
            new[] { (yerba, 3m), (queso, 1.25m) });
        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, venta.Id);
        Assert.Equal(0, venta.Numero);
        Assert.Equal("Consumidor final", venta.Cliente);
        Assert.Equal(MedioPago.Efectivo, venta.MedioPago);
        Assert.Equal(EstadoVenta.Cobrada, venta.Estado);
        Assert.Null(venta.FechaAnulacionUtc);
        Assert.InRange(venta.FechaUtc, antes, despues);
        Assert.Equal(2, venta.Lineas.Count);
        Assert.Equal(26725.00m, venta.Total);
        Assert.Equal(4.25m, venta.CantidadItems);

        var lineaYerba = Assert.Single(venta.Lineas, l => l.ProductoId == yerba.Id);
        Assert.Equal(venta.Id, lineaYerba.VentaId);
        Assert.Equal("Yerba mate Playadito 1 kg", lineaYerba.NombreProducto);
        Assert.Equal(TipoVenta.Unidad, lineaYerba.TipoVenta);
        Assert.Equal(5200m, lineaYerba.PrecioUnitario);
        Assert.Equal(3m, lineaYerba.Cantidad);
        Assert.Equal(15600m, lineaYerba.Subtotal);

        var lineaQueso = Assert.Single(venta.Lineas, l => l.ProductoId == queso.Id);
        Assert.Equal("Queso cremoso", lineaQueso.NombreProducto);
        Assert.Equal(TipoVenta.Peso, lineaQueso.TipoVenta);
        Assert.Equal(8900m, lineaQueso.PrecioUnitario);
        Assert.Equal(1.25m, lineaQueso.Cantidad);
        Assert.Equal(11125.00m, lineaQueso.Subtotal);

        Assert.Equal(21m, yerba.StockActual);
        Assert.Equal(2.15m, queso.StockActual);
    }

    [Fact]
    public void Crear_RecortaElNombreDelClienteYGuardaVentaFiadaRegistrada()
    {
        var producto = CrearProducto();
        var clienteFiadoId = Guid.NewGuid();

        var venta = Venta.Crear(
            "  María González  ",
            MedioPago.Fiado,
            new[] { (producto, 1m) },
            clienteFiadoId: clienteFiadoId);

        Assert.Equal("María González", venta.Cliente);
        Assert.Equal(MedioPago.Fiado, venta.MedioPago);
        Assert.Equal(clienteFiadoId, venta.ClienteFiadoId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("consumidor final")]
    public void Crear_VentaFiadaSinClienteReal_LanzaExcepcionDeNegocio(string? cliente)
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear(cliente, MedioPago.Fiado, new[] { (producto, 1m) }, clienteFiadoId: Guid.NewGuid()),
            "venta_cliente_fiado_requerido");

        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Crear_VentaFiadaSinClienteRegistrado_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear("María González", MedioPago.Fiado, new[] { (producto, 1m) }),
            "venta_cliente_fiado_requerido");

        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Crear_VentaFiadaConClienteVacio_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear("María González", MedioPago.Fiado, new[] { (producto, 1m) }, clienteFiadoId: Guid.Empty),
            "venta_cliente_fiado_requerido");

        Assert.Equal(24m, producto.StockActual);
    }

    [Theory]
    [InlineData(MedioPago.Efectivo)]
    [InlineData(MedioPago.Tarjeta)]
    [InlineData(MedioPago.Transferencia)]
    public void Crear_VentaNoFiadaConClienteFiado_LanzaExcepcionDeNegocio(MedioPago medioPago)
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear(null, medioPago, new[] { (producto, 1m) }, clienteFiadoId: Guid.NewGuid()),
            "venta_cliente_fiado_invalido");

        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Crear_ClienteDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();
        var cliente = new string('c', Venta.ClienteMaxLength + 1);

        AssertBusinessRule(
            () => Venta.Crear(cliente, MedioPago.Efectivo, new[] { (producto, 1m) }),
            "venta_cliente_invalido");
    }

    [Fact]
    public void Crear_SinLineas_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, Array.Empty<(Producto, decimal)>()),
            "venta_sin_lineas");
    }

    [Fact]
    public void Crear_MedioDePagoNoDefinido_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear(null, (MedioPago)99, new[] { (producto, 1m) }),
            "venta_medio_pago_invalido");
    }

    [Fact]
    public void Crear_ProductoDuplicado_LanzaExcepcionDeNegocioSinTocarStock()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 2m), (producto, 1m) }),
            "venta_producto_duplicado");

        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Crear_SiUnaLineaNoTieneStock_NoDescuentaLasAnteriores()
    {
        var primero = CrearProducto(stock: 10m);
        var segundo = CrearProducto("Agua mineral 500 ml", 900m, TipoVenta.Unidad, stock: 1m);

        var excepcion = AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, new[] { (primero, 2m), (segundo, 2m) }),
            "venta_stock_insuficiente");

        Assert.Contains("Agua mineral 500 ml", excepcion.Message);
        Assert.Equal(10m, primero.StockActual);
        Assert.Equal(1m, segundo.StockActual);
    }

    [Fact]
    public void Crear_ProductoInactivo_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();
        producto.Desactivar();

        AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 1m) }),
            "venta_producto_inactivo");

        Assert.Equal(24m, producto.StockActual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void Crear_CantidadInvalidaEnProductoPorPeso_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        var producto = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.7m);

        AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, cantidad) }),
            "venta_cantidad_invalida");

        Assert.Equal(3.7m, producto.StockActual);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.25)]
    public void Crear_ProductoPorUnidadConCantidadFraccionaria_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        var producto = CrearProducto(stock: 24m);

        var excepcion = AssertBusinessRule(
            () => Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, cantidad) }),
            "venta_cantidad_invalida");

        Assert.Contains("por unidad", excepcion.Message);
        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Crear_ProductoPorPesoConDecimales_EsValidoYRedondeaElSubtotal()
    {
        var producto = CrearProducto("Queso cremoso", 999.99m, TipoVenta.Peso, stock: 2m);

        var venta = Venta.Crear(null, MedioPago.Tarjeta, new[] { (producto, 1.25m) });

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(1.25m, linea.Cantidad);
        Assert.Equal(1249.99m, linea.Subtotal);
        Assert.Equal(1249.99m, venta.Total);
        Assert.Equal(0.75m, producto.StockActual);
    }

    [Fact]
    public void Crear_ProductoPorPesoVendidoEnGramos_CalculaSubtotalYDescuentaStockEnKilogramos()
    {
        var jamon = CrearProducto("Jamón cocido", 12500m, TipoVenta.Peso, stock: 1.8m);

        // 250 g = 0,25 kg
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (jamon, 0.25m) });

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(0.25m, linea.Cantidad);
        Assert.Equal(3125m, linea.Subtotal);
        Assert.Equal(3125m, venta.Total);
        Assert.Equal(1.55m, jamon.StockActual);
    }

    [Fact]
    public void Crear_ProductoPorPesoConUnGramo_RedondeaElSubtotalAlCentavo()
    {
        var queso = CrearProducto("Queso cremoso", 999.99m, TipoVenta.Peso, stock: 1m);

        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (queso, 0.001m) });

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(1.00m, linea.Subtotal);
        Assert.Equal(0.999m, queso.StockActual);
    }

    [Fact]
    public void Crear_GuardaElPrecioDelMomentoAunqueLuegoCambieElProducto()
    {
        var producto = CrearProducto(precio: 5200m);
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 2m) });

        producto.Actualizar(
            producto.Nombre,
            null,
            producto.Categoria,
            7900m,
            producto.TipoVenta,
            producto.StockMinimo);

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(5200m, linea.PrecioUnitario);
        Assert.Equal(10400m, linea.Subtotal);
        Assert.Equal(10400m, venta.Total);
        Assert.Equal(7900m, producto.PrecioVenta);
    }

    [Fact]
    public void Crear_TomaElNombreActualDelProductoComoSnapshot()
    {
        var producto = CrearProducto();
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 1m) });

        producto.Actualizar(
            "Yerba mate Playadito 500 g",
            null,
            producto.Categoria,
            producto.PrecioVenta,
            producto.TipoVenta,
            producto.StockMinimo);

        Assert.Equal("Yerba mate Playadito 1 kg", Assert.Single(venta.Lineas).NombreProducto);
    }

    [Fact]
    public void Anular_CambiaEstadoYGuardaFechaSinEliminarLineas()
    {
        var producto = CrearProducto();
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 2m) });
        var antes = DateTime.UtcNow;

        venta.Anular();
        var despues = DateTime.UtcNow;

        Assert.Equal(EstadoVenta.Anulada, venta.Estado);
        Assert.NotNull(venta.FechaAnulacionUtc);
        Assert.InRange(venta.FechaAnulacionUtc!.Value, antes, despues);
        Assert.Single(venta.Lineas);
        Assert.Equal(10400m, venta.Total);
    }

    [Fact]
    public void Anular_ConFechaExplicita_UsaEsaFecha()
    {
        var producto = CrearProducto();
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 1m) });
        var fecha = new DateTime(2026, 12, 15, 10, 30, 0, DateTimeKind.Utc);

        venta.Anular(fecha);

        Assert.Equal(fecha, venta.FechaAnulacionUtc);
    }

    [Fact]
    public void Anular_DosVeces_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();
        var venta = Venta.Crear(null, MedioPago.Efectivo, new[] { (producto, 1m) });
        venta.Anular();

        AssertBusinessRule(() => venta.Anular(), "venta_ya_anulada");
    }
}
