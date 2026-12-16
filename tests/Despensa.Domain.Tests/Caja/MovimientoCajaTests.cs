using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Ventas;

namespace Despensa.Domain.Tests.Caja;

public class MovimientoCajaTests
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
        var ventaId = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

        var movimiento = MovimientoCaja.Crear(
            ventaId,
            TipoMovimientoCaja.Ingreso,
            MedioPago.Efectivo,
            10400m,
            "  Venta  ",
            fecha);

        Assert.NotEqual(Guid.Empty, movimiento.Id);
        Assert.Equal(ventaId, movimiento.VentaId);
        Assert.Equal(TipoMovimientoCaja.Ingreso, movimiento.Tipo);
        Assert.Equal(MedioPago.Efectivo, movimiento.MedioPago);
        Assert.Equal(10400m, movimiento.Monto);
        Assert.Equal("Venta", movimiento.Concepto);
        Assert.Equal(fecha, movimiento.FechaUtc);
    }

    [Fact]
    public void Crear_SinVentaAsociada_PermiteMovimientosDeCobroDeFiado()
    {
        var movimiento = MovimientoCaja.Crear(
            null,
            TipoMovimientoCaja.Ingreso,
            MedioPago.Efectivo,
            100m,
            "Cobro de fiado");

        Assert.Null(movimiento.VentaId);
        Assert.Equal(TipoMovimientoCaja.Ingreso, movimiento.Tipo);
        Assert.Equal(100m, movimiento.Monto);
        Assert.Equal("Cobro de fiado", movimiento.Concepto);
    }

    [Fact]
    public void Crear_ConVentaVacia_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoCaja.Crear(Guid.Empty, TipoMovimientoCaja.Ingreso, MedioPago.Efectivo, 100m, "Venta"),
            "caja_movimiento_invalido");
    }

    [Fact]
    public void Crear_ConTipoOMedioDePagoInvalidos_LanzaExcepcionDeNegocio()
    {
        var ventaId = Guid.NewGuid();

        AssertBusinessRule(
            () => MovimientoCaja.Crear(ventaId, (TipoMovimientoCaja)99, MedioPago.Efectivo, 100m, "Venta"),
            "caja_movimiento_invalido");
        AssertBusinessRule(
            () => MovimientoCaja.Crear(ventaId, TipoMovimientoCaja.Ingreso, (MedioPago)99, 100m, "Venta"),
            "caja_movimiento_invalido");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.999)]
    public void Crear_ConMontoInvalido_LanzaExcepcionDeNegocio(decimal monto)
    {
        AssertBusinessRule(
            () => MovimientoCaja.Crear(Guid.NewGuid(), TipoMovimientoCaja.Ingreso, MedioPago.Efectivo, monto, "Venta"),
            "caja_monto_invalido");
    }

    [Fact]
    public void Crear_ConMontoSuperiorAlMaximo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoCaja.Crear(
                Guid.NewGuid(),
                TipoMovimientoCaja.Ingreso,
                MedioPago.Efectivo,
                MovimientoCaja.MontoMaximo + 1m,
                "Venta"),
            "caja_monto_invalido");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinConcepto_LanzaExcepcionDeNegocio(string concepto)
    {
        AssertBusinessRule(
            () => MovimientoCaja.Crear(Guid.NewGuid(), TipoMovimientoCaja.Egreso, MedioPago.Tarjeta, 100m, concepto),
            "caja_concepto_invalido");
    }

    [Fact]
    public void Crear_ConConceptoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var concepto = new string('x', MovimientoCaja.ConceptoMaxLength + 1);

        AssertBusinessRule(
            () => MovimientoCaja.Crear(Guid.NewGuid(), TipoMovimientoCaja.Egreso, MedioPago.Tarjeta, 100m, concepto),
            "caja_concepto_invalido");
    }
}
