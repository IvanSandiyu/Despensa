using Despensa.Domain.Productos;

namespace Despensa.Application.Productos;

public sealed record ProductoResponse(
    Guid Id,
    string Nombre,
    string? CodigoBarras,
    Guid? ProveedorId,
    string? Proveedor,
    decimal? PrecioCosto,
    string? CodigoProveedor,
    int? UnidadesPorCaja,
    decimal? GananciaPorcentaje,
    string Categoria,
    decimal Precio,
    TipoVenta TipoVenta,
    decimal Stock,
    decimal StockMinimo,
    bool Activo,
    DateTime FechaCreacionUtc,
    DateTime FechaActualizacionUtc)
{
    public static ProductoResponse Desde(Producto producto, string? proveedorNombre = null)
    {
        return new ProductoResponse(
            producto.Id,
            producto.Nombre,
            producto.CodigoBarras,
            producto.ProveedorId,
            proveedorNombre ?? producto.Proveedor?.Nombre,
            producto.PrecioCosto,
            producto.CodigoProveedor,
            producto.UnidadesPorCaja,
            producto.GananciaPorcentaje,
            producto.Categoria,
            producto.PrecioVenta,
            producto.TipoVenta,
            producto.StockActual,
            producto.StockMinimo,
            producto.Activo,
            producto.FechaCreacionUtc,
            producto.FechaActualizacionUtc);
    }
}
