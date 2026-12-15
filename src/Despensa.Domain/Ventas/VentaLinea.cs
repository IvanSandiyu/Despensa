using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Ventas;

public sealed class VentaLinea
{
    public Guid Id { get; private set; }
    public Guid VentaId { get; private set; }
    public Guid ProductoId { get; private set; }
    public string NombreProducto { get; private set; } = string.Empty;
    public TipoVenta TipoVenta { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal Cantidad { get; private set; }
    public decimal Subtotal { get; private set; }

    private VentaLinea()
    {
    }

    /// <summary>
    /// Crea una línea tomando una foto del nombre, tipo de venta y precio del producto
    /// en el momento de la operación. El precio no se actualiza si luego cambia el catálogo.
    /// </summary>
    internal static VentaLinea Crear(Producto producto, decimal cantidad)
    {
        if (cantidad <= 0)
        {
            throw new BusinessRuleException(
                "venta_cantidad_invalida",
                "La cantidad vendida debe ser mayor a cero.");
        }

        if (cantidad > Producto.CantidadMaxima)
        {
            throw new BusinessRuleException(
                "venta_cantidad_invalida",
                "La cantidad vendida supera el máximo permitido.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "venta_cantidad_invalida",
                "La cantidad vendida no puede tener más de 3 decimales.");
        }

        if (producto.TipoVenta == TipoVenta.Unidad && decimal.Truncate(cantidad) != cantidad)
        {
            throw new BusinessRuleException(
                "venta_cantidad_invalida",
                $"El producto '{producto.Nombre}' se vende por unidad: la cantidad debe ser un número entero.");
        }

        if (!producto.Activo)
        {
            throw new BusinessRuleException(
                "venta_producto_inactivo",
                $"El producto '{producto.Nombre}' está inactivo y no se puede vender.");
        }

        if (producto.StockActual < cantidad)
        {
            throw new BusinessRuleException(
                "venta_stock_insuficiente",
                $"No hay stock suficiente de '{producto.Nombre}'. Disponible: {producto.StockActual:0.###}, solicitado: {cantidad:0.###}.");
        }

        return new VentaLinea
        {
            Id = Guid.NewGuid(),
            ProductoId = producto.Id,
            NombreProducto = producto.Nombre,
            TipoVenta = producto.TipoVenta,
            PrecioUnitario = producto.PrecioVenta,
            Cantidad = cantidad,
            Subtotal = Math.Round(producto.PrecioVenta * cantidad, 2, MidpointRounding.AwayFromZero)
        };
    }

    internal void AsignarVenta(Guid ventaId)
    {
        VentaId = ventaId;
    }
}
