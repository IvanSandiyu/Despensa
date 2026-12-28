using Despensa.Domain.Common;
using Despensa.Domain.Compras;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Tests.Compras;

public class CompraTests
{
    private static Producto CrearProducto(
        string nombre = "Yerba mate Playadito 1 kg",
        decimal precio = 5200m,
        TipoVenta tipoVenta = TipoVenta.Unidad,
        decimal stock = 24m,
        int? unidadesPorCaja = null)
    {
        return Producto.Crear(
            nombre,
            null,
            "Almacén",
            precio,
            tipoVenta,
            stock,
            0m,
            unidadesPorCaja: unidadesPorCaja);
    }

    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        return excepcion;
    }

    [Fact]
    public void Crear_ConLineasValidas_GuardaSnapshotCalculaTotalesYQuedaPendiente()
    {
        var proveedorId = Guid.NewGuid();
        var yerba = CrearProducto();
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3.4m);
        var antes = DateTime.UtcNow;

        var compra = Compra.Crear(
            proveedorId,
            "  Factura A 0001-00001234  ",
            new[] { (yerba, 10m, 4000m), (queso, 2.5m, 6500m) });
        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, compra.Id);
        Assert.Equal(0, compra.Numero);
        Assert.Equal(proveedorId, compra.ProveedorId);
        Assert.Equal("Factura A 0001-00001234", compra.Comprobante);
        Assert.Equal(EstadoCompra.Pendiente, compra.Estado);
        Assert.Null(compra.FechaRecepcionUtc);
        Assert.InRange(compra.FechaUtc, antes, despues);
        Assert.Equal(2, compra.Lineas.Count);
        Assert.Equal(56250.00m, compra.Total);
        Assert.Equal(12.5m, compra.CantidadItems);
        Assert.Equal(24m, yerba.StockActual);
        Assert.Equal(3.4m, queso.StockActual);

        var lineaYerba = Assert.Single(compra.Lineas, l => l.ProductoId == yerba.Id);
        Assert.Equal(compra.Id, lineaYerba.CompraId);
        Assert.Equal("Yerba mate Playadito 1 kg", lineaYerba.NombreProducto);
        Assert.Equal(TipoVenta.Unidad, lineaYerba.TipoVenta);
        Assert.Equal(4000m, lineaYerba.PrecioUnitario);
        Assert.Equal(10m, lineaYerba.Cantidad);
        Assert.Equal(40000m, lineaYerba.Subtotal);

        var lineaQueso = Assert.Single(compra.Lineas, l => l.ProductoId == queso.Id);
        Assert.Equal(compra.Id, lineaQueso.CompraId);
        Assert.Equal("Queso cremoso", lineaQueso.NombreProducto);
        Assert.Equal(TipoVenta.Peso, lineaQueso.TipoVenta);
        Assert.Equal(6500m, lineaQueso.PrecioUnitario);
        Assert.Equal(2.5m, lineaQueso.Cantidad);
        Assert.Equal(16250.00m, lineaQueso.Subtotal);
    }

    [Fact]
    public void Crear_SinProveedor_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Compra.Crear(Guid.Empty, null, new[] { (producto, 1m, 100m) }),
            "compra_proveedor_invalido");
    }

    [Fact]
    public void Crear_SinLineas_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), null, Array.Empty<(Producto, decimal, decimal)>()),
            "compra_sin_lineas");
    }

    [Fact]
    public void Crear_ComprobanteDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();
        var comprobante = new string('x', Compra.ComprobanteMaxLength + 1);

        AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), comprobante, new[] { (producto, 1m, 100m) }),
            "compra_comprobante_invalido");
    }

    [Fact]
    public void Crear_ProductoDuplicado_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        var excepcion = AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 1m, 100m), (producto, 2m, 100m) }),
            "compra_producto_duplicado");

        Assert.Contains(producto.Nombre, excepcion.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.2345)]
    public void Crear_CantidadInvalida_LanzaExcepcionDeNegocio(decimal cantidad)
    {
        var producto = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso);

        AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), null, new[] { (producto, cantidad, 100m) }),
            "compra_cantidad_invalida");
    }

    [Fact]
    public void Crear_ProductoPorUnidadConCantidadFraccionaria_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 1.5m, 100m) }),
            "compra_cantidad_invalida");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.999)]
    public void Crear_PrecioInvalido_LanzaExcepcionDeNegocio(decimal precio)
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 1m, precio) }),
            "compra_precio_invalido");
    }

    [Fact]
    public void Crear_GuardaElNombreDelProductoComoSnapshot()
    {
        var producto = CrearProducto();
        var compra = Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 2m, 4000m) });

        producto.Actualizar(
            "Yerba nueva",
            null,
            producto.Categoria,
            producto.PrecioVenta,
            producto.TipoVenta,
            producto.StockMinimo);

        Assert.Equal("Yerba mate Playadito 1 kg", Assert.Single(compra.Lineas).NombreProducto);
        Assert.Equal(8000m, compra.Total);
    }

    [Fact]
    public void Crear_CompraPorCaja_CalculaUnidadesYTotalPorCaja()
    {
        var alfajor = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            0m,
            unidadesPorCaja: 24);

        var compra = Compra.Crear(
            Guid.NewGuid(),
            null,
            new[] { new Compra.Item(alfajor, 2m, 12000m, EsCaja: true) });

        var linea = Assert.Single(compra.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(24, linea.UnidadesPorCaja);
        Assert.Equal(2m, linea.Cantidad);
        Assert.Equal(48m, linea.CantidadEnUnidades);
        Assert.Equal(48m, compra.CantidadItems);
        Assert.Equal(24000m, compra.Total);
    }

    [Fact]
    public void Crear_ProductoConCajaSinMarcarCaja_SeRegistraComoUnidadesSueltas()
    {
        var alfajor = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            0m,
            unidadesPorCaja: 24);

        var compra = Compra.Crear(
            Guid.NewGuid(),
            null,
            new[] { new Compra.Item(alfajor, 3m, 1000m) });

        var linea = Assert.Single(compra.Lineas);
        Assert.False(linea.EsCaja);
        Assert.Null(linea.UnidadesPorCaja);
        Assert.Equal(3m, linea.CantidadEnUnidades);
        Assert.Equal(3m, compra.CantidadItems);
    }

    [Fact]
    public void Crear_ProductoPorPesoMarcadoComoCaja_ConvierteGramosPorCajaAKilogramos()
    {
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3m, unidadesPorCaja: 5000);

        var compra = Compra.Crear(
            Guid.NewGuid(),
            null,
            new[] { new Compra.Item(queso, 2m, 40000m, EsCaja: true) });

        var linea = Assert.Single(compra.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(TipoVenta.Peso, linea.TipoVenta);
        Assert.Equal(5000, linea.UnidadesPorCaja);
        Assert.Equal(2m, linea.Cantidad);
        Assert.Equal(10m, linea.CantidadEnUnidades);
        Assert.Equal(10m, compra.CantidadItems);
        Assert.Equal(80000m, compra.Total);
    }

    [Fact]
    public void Crear_ProductoPorPesoPorCajaConGramosEnLinea_SinConfigurarEnProducto()
    {
        var queso = CrearProducto("Queso cremoso", 8900m, TipoVenta.Peso, 3m);

        var compra = Compra.Crear(
            Guid.NewGuid(),
            null,
            new[] { new Compra.Item(queso, 1m, 30000m, EsCaja: true, UnidadesPorCaja: 3000) });

        var linea = Assert.Single(compra.Lineas);
        Assert.Equal(3000, linea.UnidadesPorCaja);
        Assert.Equal(3m, linea.CantidadEnUnidades);
        Assert.Equal(30000m, linea.Subtotal);
    }

    [Fact]
    public void Crear_CompraPorCajaConUnidadesEnLinea_UsaUnidadesIndicadas()
    {
        var producto = CrearProducto();

        var compra = Compra.Crear(
            Guid.NewGuid(),
            null,
            new[]
            {
                new Compra.Item(producto, 2m, 1200m, EsCaja: true, UnidadesPorCaja: 24)
            });

        var linea = Assert.Single(compra.Lineas);
        Assert.True(linea.EsCaja);
        Assert.Equal(24, linea.UnidadesPorCaja);
        Assert.Equal(48m, linea.CantidadEnUnidades);
        Assert.Equal(48m, compra.CantidadItems);
        Assert.Equal(2400m, compra.Total);
    }

    [Fact]
    public void Crear_ProductoSinCajaMarcadoComoCaja_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();

        AssertBusinessRule(
            () => Compra.Crear(
                Guid.NewGuid(),
                null,
                new[] { new Compra.Item(producto, 1m, 100m, EsCaja: true) }),
            "compra_producto_sin_unidades_por_caja");
    }

    [Fact]
    public void Crear_CantidadDeCajasFraccionaria_LanzaExcepcionDeNegocio()
    {
        var alfajor = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            0m,
            unidadesPorCaja: 24);

        AssertBusinessRule(
            () => Compra.Crear(
                Guid.NewGuid(),
                null,
                new[] { new Compra.Item(alfajor, 1.5m, 12000m, EsCaja: true) }),
            "compra_cantidad_invalida");
    }

    [Fact]
    public void Recibir_CambiaEstadoYGuardaFecha()
    {
        var producto = CrearProducto();
        var compra = Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 2m, 4000m) });
        var fecha = new DateTime(2026, 12, 15, 15, 0, 0, DateTimeKind.Utc);

        compra.Recibir(fecha);

        Assert.Equal(EstadoCompra.Recibida, compra.Estado);
        Assert.Equal(fecha, compra.FechaRecepcionUtc);
    }

    [Fact]
    public void Recibir_DosVeces_LanzaExcepcionDeNegocio()
    {
        var producto = CrearProducto();
        var compra = Compra.Crear(Guid.NewGuid(), null, new[] { (producto, 2m, 4000m) });
        compra.Recibir();

        AssertBusinessRule(() => compra.Recibir(), "compra_ya_recibida");
    }
}
