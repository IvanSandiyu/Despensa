namespace Despensa.Application.Proveedores.CrearProveedor;

public sealed record CrearProveedorCommand(
    string Nombre,
    string? Rubro = null,
    string? Contacto = null,
    string? Telefono = null);
