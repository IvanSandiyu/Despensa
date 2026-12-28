using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Tests.Productos;

public class ProductoTests
{
    private static Producto CrearValido()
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

    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        return excepcion;
    }

    [Fact]
    public void Crear_ConDatosValidos_InicializaCamposYQuedaActivo()
    {
        var antes = DateTime.UtcNow;
        var producto = CrearValido();
        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, producto.Id);
        Assert.Equal("Yerba mate Playadito 1 kg", producto.Nombre);
        Assert.Equal("7790072000011", producto.CodigoBarras);
        Assert.Equal("Almacén", producto.Categoria);
        Assert.Equal(5200m, producto.PrecioVenta);
        Assert.Equal(TipoVenta.Unidad, producto.TipoVenta);
        Assert.Equal(24m, producto.StockActual);
        Assert.Equal(8m, producto.StockMinimo);
        Assert.True(producto.Activo);
        Assert.InRange(producto.FechaCreacionUtc, antes, despues);
        Assert.Equal(producto.FechaCreacionUtc, producto.FechaActualizacionUtc);
    }

    [Fact]
    public void Crear_GeneraIdentificadoresDistintos()
    {
        var primero = CrearValido();
        var segundo = CrearValido();

        Assert.NotEqual(primero.Id, segundo.Id);
    }

    [Fact]
    public void Crear_NormalizaNombreCategoriaYRecortaCodigoDeBarras()
    {
        var producto = Producto.Crear(
            "  Queso cremoso  ",
            "  2000000000011  ",
            "  Fiambrería  ",
            8900m,
            TipoVenta.Peso,
            3.4m,
            2m);

        Assert.Equal("Queso cremoso", producto.Nombre);
        Assert.Equal("2000000000011", producto.CodigoBarras);
        Assert.Equal("Fiambrería", producto.Categoria);
        Assert.Equal(3.4m, producto.StockActual);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_CodigoDeBarrasVacio_SeGuardaComoNulo(string? codigoBarras)
    {
        var producto = Producto.Crear(
            "Producto sin código",
            codigoBarras,
            "Almacén",
            100m,
            TipoVenta.Unidad,
            0m,
            0m);

        Assert.Null(producto.CodigoBarras);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("   ")]
    public void Crear_NombreInvalido_LanzaExcepcionDeNegocio(string nombre)
    {
        AssertBusinessRule(
            () => Producto.Crear(nombre, null, "Almacén", 100m, TipoVenta.Unidad, 0m, 0m),
            "producto_nombre_invalido");
    }

    [Fact]
    public void Crear_NombreDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var nombre = new string('a', Producto.NombreMaxLength + 1);

        AssertBusinessRule(
            () => Producto.Crear(nombre, null, "Almacén", 100m, TipoVenta.Unidad, 0m, 0m),
            "producto_nombre_invalido");
    }

    [Fact]
    public void Crear_NombreEnElLimite_EsValido()
    {
        var nombre = new string('a', Producto.NombreMaxLength);

        var producto = Producto.Crear(nombre, null, "Almacén", 100m, TipoVenta.Unidad, 0m, 0m);

        Assert.Equal(nombre, producto.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_CategoriaVacia_LanzaExcepcionDeNegocio(string categoria)
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, categoria, 100m, TipoVenta.Unidad, 0m, 0m),
            "producto_categoria_invalida");
    }

    [Fact]
    public void Crear_CategoriaDemasiadoLarga_LanzaExcepcionDeNegocio()
    {
        var categoria = new string('c', Producto.CategoriaMaxLength + 1);

        AssertBusinessRule(
            () => Producto.Crear("Producto", null, categoria, 100m, TipoVenta.Unidad, 0m, 0m),
            "producto_categoria_invalida");
    }

    [Fact]
    public void Crear_CodigoDeBarrasDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var codigo = new string('9', Producto.CodigoBarrasMaxLength + 1);

        AssertBusinessRule(
            () => Producto.Crear("Producto", codigo, "Almacén", 100m, TipoVenta.Unidad, 0m, 0m),
            "producto_codigo_barras_invalido");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Crear_PrecioNoPositivo_LanzaExcepcionDeNegocio(decimal precio)
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", precio, TipoVenta.Unidad, 0m, 0m),
            "producto_precio_invalido");
    }

    [Fact]
    public void Crear_PrecioConMasDeDosDecimales_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 10.999m, TipoVenta.Unidad, 0m, 0m),
            "producto_precio_invalido");
    }

    [Fact]
    public void Crear_PrecioSuperiorAlMaximo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", Producto.PrecioMaximo + 1m, TipoVenta.Unidad, 0m, 0m),
            "producto_precio_invalido");
    }

    [Fact]
    public void Crear_TipoDeVentaNoDefinido_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 100m, (TipoVenta)99, 0m, 0m),
            "producto_tipo_venta_invalido");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.001)]
    public void Crear_StockInicialNegativo_LanzaExcepcionDeNegocio(decimal stockInicial)
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 100m, TipoVenta.Unidad, stockInicial, 0m),
            "producto_cantidad_invalida");
    }

    [Fact]
    public void Crear_StockInicialConMasDeTresDecimales_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 100m, TipoVenta.Peso, 1.2345m, 0m),
            "producto_cantidad_invalida");
    }

    [Fact]
    public void Crear_StockMinimoNegativo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 100m, TipoVenta.Unidad, 0m, -3m),
            "producto_cantidad_invalida");
    }

    [Fact]
    public void Crear_StockMinimoConMasDeTresDecimales_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear("Producto", null, "Almacén", 100m, TipoVenta.Peso, 0m, 0.1234m),
            "producto_cantidad_invalida");
    }

    [Fact]
    public void Actualizar_CambiaDatosDelCatalogoSinTocarStockNiEstado()
    {
        var producto = CrearValido();
        var idOriginal = producto.Id;
        var creacionOriginal = producto.FechaCreacionUtc;

        var antes = DateTime.UtcNow;
        producto.Actualizar(
            "  Yerba mate Playadito 500 g  ",
            "  7790072000099  ",
            "  Almacén  ",
            2900.50m,
            TipoVenta.Peso,
            4.5m);
        var despues = DateTime.UtcNow;

        Assert.Equal(idOriginal, producto.Id);
        Assert.Equal("Yerba mate Playadito 500 g", producto.Nombre);
        Assert.Equal("7790072000099", producto.CodigoBarras);
        Assert.Equal("Almacén", producto.Categoria);
        Assert.Equal(2900.50m, producto.PrecioVenta);
        Assert.Equal(TipoVenta.Peso, producto.TipoVenta);
        Assert.Equal(4.5m, producto.StockMinimo);
        Assert.Equal(24m, producto.StockActual);
        Assert.True(producto.Activo);
        Assert.Equal(creacionOriginal, producto.FechaCreacionUtc);
        Assert.InRange(producto.FechaActualizacionUtc, antes, despues);
    }

    [Fact]
    public void Actualizar_ConDatosInvalidos_NoModificaElProducto()
    {
        var producto = CrearValido();

        AssertBusinessRule(
            () => producto.Actualizar(
                "Nombre nuevo",
                "7790072000099",
                "Almacén",
                -10m,
                TipoVenta.Peso,
                5m),
            "producto_precio_invalido");

        Assert.Equal("Yerba mate Playadito 1 kg", producto.Nombre);
        Assert.Equal("7790072000011", producto.CodigoBarras);
        Assert.Equal(5200m, producto.PrecioVenta);
        Assert.Equal(TipoVenta.Unidad, producto.TipoVenta);
        Assert.Equal(8m, producto.StockMinimo);
        Assert.Equal(24m, producto.StockActual);
    }

    [Fact]
    public void Actualizar_CodigoDeBarrasVacio_SeGuardaComoNulo()
    {
        var producto = CrearValido();

        producto.Actualizar("Yerba mate Playadito 1 kg", "   ", "Almacén", 5200m, TipoVenta.Unidad, 8m);

        Assert.Null(producto.CodigoBarras);
    }

    [Fact]
    public void Crear_ConProveedorCostoYCodigo_GuardaDatosNormalizados()
    {
        var proveedorId = Guid.NewGuid();

        var producto = Producto.Crear(
            "Yerba mate",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            0m,
            3m,
            1200.50m,
            proveedorId,
            "  A-1  ");

        Assert.Equal(proveedorId, producto.ProveedorId);
        Assert.Equal(1200.50m, producto.PrecioCosto);
        Assert.Equal("A-1", producto.CodigoProveedor);
        Assert.Null(producto.Proveedor);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10.123)]
    [InlineData(100000000)]
    public void Crear_PrecioCostoInvalido_LanzaExcepcionDeNegocio(decimal precioCosto)
    {
        AssertBusinessRule(
            () => Producto.Crear(
                "Yerba mate",
                null,
                "Almacén",
                5200m,
                TipoVenta.Unidad,
                0m,
                3m,
                precioCosto),
            "producto_precio_costo_invalido");
    }

    [Fact]
    public void Crear_ProveedorVacioOCodigoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => Producto.Crear(
                "Yerba mate",
                null,
                "Almacén",
                5200m,
                TipoVenta.Unidad,
                0m,
                3m,
                proveedorId: Guid.Empty),
            "producto_proveedor_invalido");

        AssertBusinessRule(
            () => Producto.Crear(
                "Yerba mate",
                null,
                "Almacén",
                5200m,
                TipoVenta.Unidad,
                0m,
                3m,
                codigoProveedor: new string('A', Producto.CodigoProveedorMaxLength + 1)),
            "producto_codigo_proveedor_invalido");
    }

    [Fact]
    public void Crear_ConUnidadesPorCaja_GuardaElValor()
    {
        var producto = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            3m,
            unidadesPorCaja: 24);

        Assert.Equal(24, producto.UnidadesPorCaja);
    }

    [Fact]
    public void Crear_ProductoPorPesoConGramosPorCaja_GuardaElValor()
    {
        var producto = Producto.Crear(
            "Queso cremoso",
            null,
            "Fiambrería",
            8900m,
            TipoVenta.Peso,
            0m,
            3m,
            unidadesPorCaja: 5000);

        Assert.Equal(TipoVenta.Peso, producto.TipoVenta);
        Assert.Equal(5000, producto.UnidadesPorCaja);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100001)]
    public void Crear_UnidadesPorCajaInvalidas_LanzaExcepcionDeNegocio(int unidadesPorCaja)
    {
        AssertBusinessRule(
            () => Producto.Crear(
                "Alfajor triple",
                null,
                "Almacén",
                1000m,
                TipoVenta.Unidad,
                0m,
                3m,
                unidadesPorCaja: unidadesPorCaja),
            "producto_unidades_por_caja_invalido");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    [InlineData(10.123)]
    public void Crear_GananciaPorcentajeInvalida_LanzaExcepcionDeNegocio(decimal ganancia)
    {
        AssertBusinessRule(
            () => Producto.Crear(
                "Alfajor triple",
                null,
                "Almacén",
                1000m,
                TipoVenta.Unidad,
                0m,
                3m,
                gananciaPorcentaje: ganancia),
            "producto_ganancia_invalida");
    }

    [Fact]
    public void Crear_ConGananciaPorcentaje_GuardaElValor()
    {
        var producto = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            3m,
            gananciaPorcentaje: 30m);

        Assert.Equal(30m, producto.GananciaPorcentaje);
        Assert.Equal(30m, producto.CalcularMargen());
    }

    [Fact]
    public void CalcularMargen_SinGananciaGuardada_SeDeduceDeCostoYPrecio()
    {
        var producto = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1300m,
            TipoVenta.Unidad,
            0m,
            3m,
            precioCosto: 1000m);

        Assert.Null(producto.GananciaPorcentaje);
        Assert.Equal(30m, producto.CalcularMargen());
    }

    [Fact]
    public void ActualizarPreciosPorCompra_ConMargen_CalculaPrecioPublicoPorUnidad()
    {
        var producto = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            3m,
            precioCosto: 500m,
            unidadesPorCaja: 24,
            gananciaPorcentaje: 30m);

        // Caja de 24 a $1200: costo unitario $50, precio público $65.
        producto.ActualizarPreciosPorCompra(1200m / 24m, producto.CalcularMargen());

        Assert.Equal(50m, producto.PrecioCosto);
        Assert.Equal(65m, producto.PrecioVenta);
        Assert.Equal(30m, producto.GananciaPorcentaje);
    }

    [Fact]
    public void ActualizarPreciosPorCompra_SinMargen_SoloActualizaCosto()
    {
        var producto = Producto.Crear(
            "Alfajor triple",
            null,
            "Almacén",
            1000m,
            TipoVenta.Unidad,
            0m,
            3m);

        producto.ActualizarPreciosPorCompra(50m, null);

        Assert.Equal(50m, producto.PrecioCosto);
        Assert.Equal(1000m, producto.PrecioVenta);
        Assert.Null(producto.GananciaPorcentaje);
    }

    [Fact]
    public void Actualizar_ProveedorCostoYCodigo_SeAsignanYSePuedenLimpiar()
    {
        var producto = CrearValido();
        var proveedorId = Guid.NewGuid();

        producto.Actualizar(
            "Yerba mate",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            3m,
            900m,
            proveedorId,
            "  ABC-9  ");

        Assert.Equal(proveedorId, producto.ProveedorId);
        Assert.Equal(900m, producto.PrecioCosto);
        Assert.Equal("ABC-9", producto.CodigoProveedor);

        producto.Actualizar(
            "Yerba mate",
            null,
            "Almacén",
            5200m,
            TipoVenta.Unidad,
            3m,
            null,
            null,
            "   ");

        Assert.Null(producto.ProveedorId);
        Assert.Null(producto.PrecioCosto);
        Assert.Null(producto.CodigoProveedor);
    }

    [Fact]
    public void DesactivarYActivar_CambianElEstadoYActualizanLaFecha()
    {
        var producto = CrearValido();
        Assert.True(producto.Activo);

        var antesDesactivar = DateTime.UtcNow;
        producto.Desactivar();
        var despuesDesactivar = DateTime.UtcNow;

        Assert.False(producto.Activo);
        Assert.InRange(producto.FechaActualizacionUtc, antesDesactivar, despuesDesactivar);
        Assert.Equal(24m, producto.StockActual);

        var antesActivar = DateTime.UtcNow;
        producto.Activar();
        var despuesActivar = DateTime.UtcNow;

        Assert.True(producto.Activo);
        Assert.InRange(producto.FechaActualizacionUtc, antesActivar, despuesActivar);
    }
}
