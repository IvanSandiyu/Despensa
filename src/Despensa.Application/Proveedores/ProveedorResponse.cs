using Despensa.Domain.Proveedores;

namespace Despensa.Application.Proveedores;

public sealed record ProveedorResponse(
    Guid Id,
    string Nombre,
    string? Rubro,
    string? Contacto,
    string? Telefono,
    bool Activo,
    DateTime FechaCreacionUtc,
    DateTime FechaActualizacionUtc)
{
    public static ProveedorResponse Desde(Proveedor proveedor)
    {
        return new ProveedorResponse(
            proveedor.Id,
            proveedor.Nombre,
            proveedor.Rubro,
            proveedor.Contacto,
            proveedor.Telefono,
            proveedor.Activo,
            proveedor.FechaCreacionUtc,
            proveedor.FechaActualizacionUtc);
    }
}
