using Despensa.Domain.Productos;

namespace Despensa.Application.Productos;

public sealed record ProductoResponse(
    Guid Id,
    string Nombre,
    string? CodigoBarras,
    string Categoria,
    decimal Precio,
    TipoVenta TipoVenta,
    decimal Stock,
    decimal StockMinimo,
    bool Activo,
    DateTime FechaCreacionUtc,
    DateTime FechaActualizacionUtc)
{
    public static ProductoResponse Desde(Producto producto)
    {
        return new ProductoResponse(
            producto.Id,
            producto.Nombre,
            producto.CodigoBarras,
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
