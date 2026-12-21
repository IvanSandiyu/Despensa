using Despensa.Domain.Productos;

namespace Despensa.Application.Productos.CrearProducto;

public sealed record CrearProductoCommand(
    string Nombre,
    string? CodigoBarras,
    string Categoria,
    decimal Precio,
    TipoVenta TipoVenta,
    decimal StockInicial,
    decimal StockMinimo,
    decimal? PrecioCosto = null,
    Guid? ProveedorId = null,
    string? CodigoProveedor = null,
    int? UnidadesPorCaja = null,
    decimal? GananciaPorcentaje = null);
