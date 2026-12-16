using Despensa.Domain.Common;
using Despensa.Domain.Fiado;

namespace Despensa.Domain.Tests.Fiado;

public class ClienteFiadoTests
{
    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        return excepcion;
    }

    [Fact]
    public void Crear_ConDatosValidos_InicializaCuentaSinDeudaYActiva()
    {
        var antes = DateTime.UtcNow;
        var cliente = ClienteFiado.Crear("  María González  ", "  351 555-0100  ");
        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, cliente.Id);
        Assert.Equal("María González", cliente.Nombre);
        Assert.Equal("351 555-0100", cliente.Telefono);
        Assert.Equal(0m, cliente.Deuda);
        Assert.True(cliente.Activo);
        Assert.InRange(cliente.FechaCreacionUtc, antes, despues);
        Assert.InRange(cliente.FechaActualizacionUtc, antes, despues);
    }

    [Fact]
    public void Crear_SinTelefono_GuardaNull()
    {
        var cliente = ClienteFiado.Crear("Juan Pérez", "   ");
        Assert.Null(cliente.Telefono);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinNombre_LanzaExcepcionDeNegocio(string nombre)
    {
        AssertBusinessRule(() => ClienteFiado.Crear(nombre), "fiado_nombre_invalido");
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var nombre = new string('c', ClienteFiado.NombreMaxLength + 1);
        AssertBusinessRule(() => ClienteFiado.Crear(nombre), "fiado_nombre_invalido");
    }

    [Fact]
    public void Crear_ConTelefonoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var telefono = new string('1', ClienteFiado.TelefonoMaxLength + 1);
        AssertBusinessRule(() => ClienteFiado.Crear("María", telefono), "fiado_telefono_invalido");
    }

    [Fact]
    public void Actualizar_CambiaDatosYFechaDeActualizacion()
    {
        var cliente = ClienteFiado.Crear("María", "351 555-0100");
        var creacion = cliente.FechaActualizacionUtc;

        cliente.Actualizar("  María González  ", null);

        Assert.Equal("María González", cliente.Nombre);
        Assert.Null(cliente.Telefono);
        Assert.True(cliente.FechaActualizacionUtc >= creacion);
        Assert.Equal(creacion, cliente.FechaCreacionUtc);
    }

    [Fact]
    public void DesactivarYActivar_CambianElEstado()
    {
        var cliente = ClienteFiado.Crear("María");

        cliente.Desactivar();
        Assert.False(cliente.Activo);

        cliente.Activar();
        Assert.True(cliente.Activo);
    }

    [Fact]
    public void RegistrarDeuda_SumaDeuda()
    {
        var cliente = ClienteFiado.Crear("María");
        var fecha = new DateTime(2026, 12, 15, 14, 0, 0, DateTimeKind.Utc);

        cliente.RegistrarDeuda(1500.50m, fecha);
        cliente.RegistrarDeuda(500m, fecha.AddDays(2));

        Assert.Equal(2000.50m, cliente.Deuda);
        Assert.Equal(fecha.AddDays(2), cliente.FechaActualizacionUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.999)]
    public void RegistrarDeuda_ConMontoInvalido_LanzaExcepcionDeNegocio(decimal monto)
    {
        var cliente = ClienteFiado.Crear("María");

        AssertBusinessRule(() => cliente.RegistrarDeuda(monto), "fiado_monto_invalido");
        Assert.Equal(0m, cliente.Deuda);
    }

    [Fact]
    public void RegistrarDeuda_SuperandoElMaximo_LanzaExcepcionDeNegocio()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(ClienteFiado.MontoMaximo);

        AssertBusinessRule(() => cliente.RegistrarDeuda(0.01m), "fiado_monto_invalido");
        Assert.Equal(ClienteFiado.MontoMaximo, cliente.Deuda);
    }

    [Fact]
    public void RegistrarPago_ReduceDeuda()
    {
        var cliente = ClienteFiado.Crear("María");
        var fechaVenta = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        cliente.RegistrarDeuda(1500m, fechaVenta);

        cliente.RegistrarPago(500m, fechaVenta.AddDays(5));

        Assert.Equal(1000m, cliente.Deuda);
    }

    [Fact]
    public void RegistrarPago_AlSaldarDeudaDejaEnCero()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(1500m);

        cliente.RegistrarPago(1500m);

        Assert.Equal(0m, cliente.Deuda);
    }

    [Fact]
    public void RegistrarPago_SuperandoLaDeuda_LanzaExcepcionYNoModifica()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(1500m);

        AssertBusinessRule(() => cliente.RegistrarPago(1500.01m), "fiado_pago_excede_deuda");
        Assert.Equal(1500m, cliente.Deuda);
    }

    [Fact]
    public void RegistrarAnulacionDeuda_RevierteTotalYDejaCuentaSinDeuda()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(1500m);

        cliente.RegistrarAnulacionDeuda(1500m);

        Assert.Equal(0m, cliente.Deuda);
    }

    [Fact]
    public void RegistrarAnulacionDeuda_SiLaDeudaEsMenor_LanzaExcepcionYNoModifica()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(1500m);
        cliente.RegistrarPago(1000m);

        AssertBusinessRule(() => cliente.RegistrarAnulacionDeuda(1000m), "fiado_saldo_insuficiente_anulacion");
        Assert.Equal(500m, cliente.Deuda);
    }

    [Fact]
    public void AsegurarSaldoParaAnulacion_NoModificaLaCuenta()
    {
        var cliente = ClienteFiado.Crear("María");
        cliente.RegistrarDeuda(1500m);

        var validado = cliente.AsegurarSaldoParaAnulacion(1000m);

        Assert.Equal(1000m, validado);
        Assert.Equal(1500m, cliente.Deuda);
    }

    [Fact]
    public void AsegurarSaldoParaAnulacion_SinSaldoSuficiente_LanzaExcepcion()
    {
        var cliente = ClienteFiado.Crear("María");

        AssertBusinessRule(
            () => cliente.AsegurarSaldoParaAnulacion(100m),
            "fiado_saldo_insuficiente_anulacion");
    }
}
