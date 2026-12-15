namespace Despensa.Application.Productos.ObtenerProductos;

public sealed record ObtenerProductosQuery(
    string? Busqueda = null,
    string? Categoria = null,
    bool SoloBajoStock = false);
