using Despensa.Domain.Common;

namespace Despensa.Domain.Proveedores;

public sealed class Proveedor
{
    public const int NombreMaxLength = 120;
    public const int RubroMaxLength = 60;
    public const int ContactoMaxLength = 120;
    public const int TelefonoMaxLength = 40;

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string? Rubro { get; private set; }
    public string? Contacto { get; private set; }
    public string? Telefono { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime FechaActualizacionUtc { get; private set; }

    private Proveedor()
    {
    }

    public static Proveedor Crear(
        string nombre,
        string? rubro = null,
        string? contacto = null,
        string? telefono = null)
    {
        var ahora = DateTime.UtcNow;

        var proveedor = new Proveedor
        {
            Id = Guid.NewGuid(),
            Activo = true,
            FechaCreacionUtc = ahora,
            FechaActualizacionUtc = ahora
        };

        proveedor.DefinirDatos(nombre, rubro, contacto, telefono);
        return proveedor;
    }

    public void Actualizar(string nombre, string? rubro, string? contacto, string? telefono)
    {
        DefinirDatos(nombre, rubro, contacto, telefono);
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Activar()
    {
        Activo = true;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Desactivar()
    {
        Activo = false;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    private void DefinirDatos(string nombre, string? rubro, string? contacto, string? telefono)
    {
        var nombreNormalizado = (nombre ?? string.Empty).Trim();
        if (nombreNormalizado.Length < 2)
        {
            throw new BusinessRuleException(
                "proveedor_nombre_invalido",
                "El nombre del proveedor debe tener al menos 2 caracteres.");
        }

        if (nombreNormalizado.Length > NombreMaxLength)
        {
            throw new BusinessRuleException(
                "proveedor_nombre_invalido",
                $"El nombre del proveedor no puede superar los {NombreMaxLength} caracteres.");
        }

        var rubroNormalizado = NormalizarOpcional(rubro);
        if (rubroNormalizado is not null && rubroNormalizado.Length > RubroMaxLength)
        {
            throw new BusinessRuleException(
                "proveedor_rubro_invalido",
                $"El rubro no puede superar los {RubroMaxLength} caracteres.");
        }

        var contactoNormalizado = NormalizarOpcional(contacto);
        if (contactoNormalizado is not null && contactoNormalizado.Length > ContactoMaxLength)
        {
            throw new BusinessRuleException(
                "proveedor_contacto_invalido",
                $"El contacto no puede superar los {ContactoMaxLength} caracteres.");
        }

        var telefonoNormalizado = NormalizarOpcional(telefono);
        if (telefonoNormalizado is not null && telefonoNormalizado.Length > TelefonoMaxLength)
        {
            throw new BusinessRuleException(
                "proveedor_telefono_invalido",
                $"El teléfono no puede superar los {TelefonoMaxLength} caracteres.");
        }

        Nombre = nombreNormalizado;
        Rubro = rubroNormalizado;
        Contacto = contactoNormalizado;
        Telefono = telefonoNormalizado;
    }

    private static string? NormalizarOpcional(string? valor)
    {
        var normalizado = (valor ?? string.Empty).Trim();
        return normalizado.Length == 0 ? null : normalizado;
    }
}
