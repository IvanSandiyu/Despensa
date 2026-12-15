using Despensa.Domain.Productos;

namespace Despensa.Infrastructure.Persistence.Seed;

/// <summary>
/// Catálogo de ejemplo que se carga solo en desarrollo (Seed:DemoProducts = true)
/// y únicamente cuando la tabla de productos está vacía.
/// </summary>
internal static class ProductosDemoSeed
{
    public static IReadOnlyList<Producto> Crear()
    {
        return
        [
            Producto.Crear("Yerba mate Playadito 1 kg", "7790072000011", "Almacén", 5200m, TipoVenta.Unidad, 24m, 8m),
            Producto.Crear("Aceite de girasol Natura 1,5 L", "7791234567890", "Almacén", 4100m, TipoVenta.Unidad, 12m, 6m),
            Producto.Crear("Leche entera La Serenísima 1 L", "7790742000018", "Lácteos", 1750m, TipoVenta.Unidad, 6m, 10m),
            Producto.Crear("Pan lactal Bimbo 500 g", "7791745000012", "Panadería", 2900m, TipoVenta.Unidad, 9m, 5m),
            Producto.Crear("Arroz Gallo Oro 1 kg", "7790070000017", "Almacén", 2350m, TipoVenta.Unidad, 18m, 6m),
            Producto.Crear("Azúcar Ledesma 1 kg", "7791234000014", "Almacén", 1900m, TipoVenta.Unidad, 4m, 8m),
            Producto.Crear("Fideos Marolio 500 g", "7791234000021", "Almacén", 1250m, TipoVenta.Unidad, 32m, 10m),
            Producto.Crear("Café La Virginia 500 g", "7791234000038", "Almacén", 7800m, TipoVenta.Unidad, 7m, 4m),
            Producto.Crear("Gaseosa Coca-Cola 2,25 L", "7791234000045", "Bebidas", 3300m, TipoVenta.Unidad, 15m, 6m),
            Producto.Crear("Agua mineral 500 ml", "7791234000052", "Bebidas", 900m, TipoVenta.Unidad, 40m, 12m),
            Producto.Crear("Queso cremoso", "2000000000011", "Fiambrería", 8900m, TipoVenta.Peso, 3.4m, 2m),
            Producto.Crear("Jamón cocido", "2000000000028", "Fiambrería", 12500m, TipoVenta.Peso, 1.8m, 2m),
            Producto.Crear("Detergente Ala 500 ml", "7791234000069", "Limpieza", 2100m, TipoVenta.Unidad, 11m, 4m),
            Producto.Crear("Papel higiénico 4 rollos", "7791234000076", "Limpieza", 2650m, TipoVenta.Unidad, 2m, 6m),
            Producto.Crear("Huevos color docena", "7791234000083", "Almacén", 3400m, TipoVenta.Unidad, 13m, 5m),
            Producto.Crear("Sal fina 500 g", "7791234000090", "Almacén", 750m, TipoVenta.Unidad, 0m, 4m),
            Producto.Crear("Manteca Sancor 200 g", "7791234000106", "Lácteos", 2300m, TipoVenta.Unidad, 5m, 4m),
            Producto.Crear("Yogur Ser 1 kg", "7791234000113", "Lácteos", 2800m, TipoVenta.Unidad, 8m, 4m)
        ];
    }
}
