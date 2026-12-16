using Despensa.Domain.Common;
using Despensa.Domain.Proveedores;

namespace Despensa.Domain.Tests.Proveedores;

public class ProveedorTests
{
    private static BusinessRuleException AssertBusinessRule(Action accion, string codigoEsperado)
    {
        var excepcion = Assert.Throws<BusinessRuleException>(accion);
        Assert.Equal(codigoEsperado, excepcion.Code);
        Assert.False(string.IsNullOrWhiteSpace(excepcion.Message));
        return excepcion;
    }

    [Fact]
    public void Crear_ConDatosValidos_InicializaActivoYRecortaCampos()
    {
        var antes = DateTime.UtcNow;

        var proveedor = Proveedor.Crear("  Distribuidora Norte  ", "  Almacén  ", "  Laura Díaz  ", "  351 555-0100  ");
        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, proveedor.Id);
        Assert.Equal("Distribuidora Norte", proveedor.Nombre);
        Assert.Equal("Almacén", proveedor.Rubro);
        Assert.Equal("Laura Díaz", proveedor.Contacto);
        Assert.Equal("351 555-0100", proveedor.Telefono);
        Assert.True(proveedor.Activo);
        Assert.InRange(proveedor.FechaCreacionUtc, antes, despues);
        Assert.InRange(proveedor.FechaActualizacionUtc, antes, despues);
    }

    [Fact]
    public void Crear_OpcionalesVacios_SeGuardanComoNull()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte", "   ", "", null);

        Assert.Null(proveedor.Rubro);
        Assert.Null(proveedor.Contacto);
        Assert.Null(proveedor.Telefono);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Crear_ConNombreDemasiadoCorto_LanzaExcepcionDeNegocio(string nombre)
    {
        AssertBusinessRule(() => Proveedor.Crear(nombre), "proveedor_nombre_invalido");
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var nombre = new string('p', Proveedor.NombreMaxLength + 1);

        AssertBusinessRule(() => Proveedor.Crear(nombre), "proveedor_nombre_invalido");
    }

    [Fact]
    public void Crear_ConRubroDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var rubro = new string('r', Proveedor.RubroMaxLength + 1);

        AssertBusinessRule(() => Proveedor.Crear("Distribuidora Norte", rubro), "proveedor_rubro_invalido");
    }

    [Fact]
    public void Crear_ConContactoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var contacto = new string('c', Proveedor.ContactoMaxLength + 1);

        AssertBusinessRule(
            () => Proveedor.Crear("Distribuidora Norte", null, contacto),
            "proveedor_contacto_invalido");
    }

    [Fact]
    public void Crear_ConTelefonoDemasiadoLargo_LanzaExcepcionDeNegocio()
    {
        var telefono = new string('1', Proveedor.TelefonoMaxLength + 1);

        AssertBusinessRule(
            () => Proveedor.Crear("Distribuidora Norte", null, null, telefono),
            "proveedor_telefono_invalido");
    }

    [Fact]
    public void Actualizar_CambiaDatosYFechaDeActualizacion()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte", "Almacén", "Laura", "351 555-0100");
        var creacion = proveedor.FechaActualizacionUtc;

        proveedor.Actualizar("  Distribuidora Sur  ", "Bebidas", null, "  ");

        Assert.Equal("Distribuidora Sur", proveedor.Nombre);
        Assert.Equal("Bebidas", proveedor.Rubro);
        Assert.Null(proveedor.Contacto);
        Assert.Null(proveedor.Telefono);
        Assert.True(proveedor.FechaActualizacionUtc >= creacion);
        Assert.Equal(creacion, proveedor.FechaCreacionUtc);
    }

    [Fact]
    public void DesactivarYActivar_CambianElEstado()
    {
        var proveedor = Proveedor.Crear("Distribuidora Norte");

        proveedor.Desactivar();
        Assert.False(proveedor.Activo);

        proveedor.Activar();
        Assert.True(proveedor.Activo);
    }
}
