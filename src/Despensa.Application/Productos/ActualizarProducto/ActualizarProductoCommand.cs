using Despensa.Domain.Productos;

namespace Despensa.Application.Productos.ActualizarProducto;

public sealed record ActualizarProductoCommand(
    Guid Id,
    string Nombre,
    string? CodigoBarras,
    string Categoria,
    decimal Precio,
    TipoVenta TipoVenta,
    decimal StockMinimo,
    decimal? PrecioCosto = null,
    Guid? ProveedorId = null,
    string? CodigoProveedor = null,
    int? UnidadesPorCaja = null,
    decimal? GananciaPorcentaje = null);
