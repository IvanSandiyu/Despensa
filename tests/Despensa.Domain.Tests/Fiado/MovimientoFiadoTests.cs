using Despensa.Domain.Common;
using Despensa.Domain.Fiado;

namespace Despensa.Domain.Tests.Fiado;

public class MovimientoFiadoTests
{
    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        return excepcion;
    }

    [Fact]
    public void Crear_VentaFiada_InicializaCampos()
    {
        var clienteId = Guid.NewGuid();
        var ventaId = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

        var movimiento = MovimientoFiado.Crear(
            clienteId,
            TipoMovimientoFiado.VentaFiada,
            5200.50m,
            ventaId,
            fecha);

        Assert.NotEqual(Guid.Empty, movimiento.Id);
        Assert.Equal(clienteId, movimiento.ClienteFiadoId);
        Assert.Equal(ventaId, movimiento.VentaId);
        Assert.Equal(TipoMovimientoFiado.VentaFiada, movimiento.Tipo);
        Assert.Equal(5200.50m, movimiento.Monto);
        Assert.Equal(fecha, movimiento.FechaUtc);
    }

    [Fact]
    public void Crear_PagoSinVentaAsociada_EsValido()
    {
        var movimiento = MovimientoFiado.Crear(
            Guid.NewGuid(),
            TipoMovimientoFiado.Pago,
            1500m);

        Assert.Null(movimiento.VentaId);
        Assert.Equal(TipoMovimientoFiado.Pago, movimiento.Tipo);
        Assert.Equal(1500m, movimiento.Monto);
    }

    [Fact]
    public void Crear_SinCliente_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoFiado.Crear(Guid.Empty, TipoMovimientoFiado.Pago, 100m),
            "fiado_movimiento_invalido");
    }

    [Fact]
    public void Crear_ConTipoNoDefinido_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoFiado.Crear(Guid.NewGuid(), (TipoMovimientoFiado)99, 100m),
            "fiado_movimiento_invalido");
    }

    [Fact]
    public void Crear_ConVentaVacia_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoFiado.Crear(Guid.NewGuid(), TipoMovimientoFiado.VentaFiada, 100m, Guid.Empty),
            "fiado_movimiento_invalido");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.999)]
    public void Crear_ConMontoInvalido_LanzaExcepcionDeNegocio(decimal monto)
    {
        AssertBusinessRule(
            () => MovimientoFiado.Crear(Guid.NewGuid(), TipoMovimientoFiado.Pago, monto),
            "fiado_monto_invalido");
    }

    [Fact]
    public void Crear_ConMontoSuperiorAlMaximo_LanzaExcepcionDeNegocio()
    {
        AssertBusinessRule(
            () => MovimientoFiado.Crear(
                Guid.NewGuid(),
                TipoMovimientoFiado.VentaFiada,
                ClienteFiado.MontoMaximo + 1m,
                Guid.NewGuid()),
            "fiado_monto_invalido");
    }
}
