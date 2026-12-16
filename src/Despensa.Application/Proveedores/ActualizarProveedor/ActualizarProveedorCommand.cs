namespace Despensa.Application.Proveedores.ActualizarProveedor;

public sealed record ActualizarProveedorCommand(
    Guid Id,
    string Nombre,
    string? Rubro = null,
    string? Contacto = null,
    string? Telefono = null);
