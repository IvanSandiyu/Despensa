using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Compras;

public sealed class CompraLinea
{
    public const decimal PrecioUnitarioMaximo = 99_999_999.99m;

    public Guid Id { get; private set; }
    public Guid CompraId { get; private set; }
    public Guid ProductoId { get; private set; }
    public string NombreProducto { get; private set; } = string.Empty;
    public TipoVenta TipoVenta { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal Cantidad { get; private set; }
    public bool EsCaja { get; private set; }
    public int? UnidadesPorCaja { get; private set; }
    public decimal Subtotal { get; private set; }

    public decimal CantidadEnUnidades
    {
        get
        {
            if (!EsCaja || !UnidadesPorCaja.HasValue)
            {
                return Cantidad;
            }

            // En productos por peso, UnidadesPorCaja representa gramos por caja.
            return TipoVenta == TipoVenta.Peso
                ? Cantidad * UnidadesPorCaja.Value / 1000m
                : Cantidad * UnidadesPorCaja.Value;
        }
    }

    private CompraLinea()
    {
    }

    internal static CompraLinea Crear(
        Producto producto,
        decimal cantidad,
        decimal precioUnitario,
        bool esCaja = false,
        int? unidadesPorCaja = null)
    {
        if (producto is null)
        {
            throw new BusinessRuleException(
                "compra_producto_no_encontrado",
                "Uno de los productos de la compra no existe.");
        }

        var unidadesCaja = esCaja ? unidadesPorCaja ?? producto.UnidadesPorCaja : null;

        if (esCaja && !unidadesCaja.HasValue)
        {
            throw new BusinessRuleException(
                "compra_producto_sin_unidades_por_caja",
                producto.TipoVenta == TipoVenta.Peso
                    ? $"Indicá cuántos gramos trae la caja de '{producto.Nombre}'."
                    : $"Indicá cuántas unidades trae la caja de '{producto.Nombre}'.");
        }

        if (unidadesCaja.HasValue &&
            (unidadesCaja.Value <= 0 || unidadesCaja.Value > Producto.UnidadesPorCajaMaximas))
        {
            throw new BusinessRuleException(
                "compra_unidades_por_caja_invalidas",
                $"Las unidades o gramos por caja deben estar entre 1 y {Producto.UnidadesPorCajaMaximas:N0}.");
        }

        if (cantidad <= 0)
        {
            throw new BusinessRuleException(
                "compra_cantidad_invalida",
                "La cantidad comprada debe ser mayor a cero.");
        }

        if (cantidad > Producto.CantidadMaxima)
        {
            throw new BusinessRuleException(
                "compra_cantidad_invalida",
                "La cantidad comprada supera el máximo permitido.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "compra_cantidad_invalida",
                "La cantidad comprada no puede tener más de 3 decimales.");
        }

        if (esCaja && decimal.Truncate(cantidad) != cantidad)
        {
            throw new BusinessRuleException(
                "compra_cantidad_invalida",
                "La cantidad de cajas debe ser un número entero.");
        }

        if (!esCaja && producto.TipoVenta == TipoVenta.Unidad && decimal.Truncate(cantidad) != cantidad)
        {
            throw new BusinessRuleException(
                "compra_cantidad_invalida",
                $"El producto '{producto.Nombre}' se maneja por unidad: la cantidad debe ser un número entero.");
        }

        if (precioUnitario <= 0)
        {
            throw new BusinessRuleException(
                "compra_precio_invalido",
                "El precio unitario de compra debe ser mayor a cero.");
        }

        if (precioUnitario > PrecioUnitarioMaximo)
        {
            throw new BusinessRuleException(
                "compra_precio_invalido",
                $"El precio unitario de compra no puede superar los {PrecioUnitarioMaximo:N2}.");
        }

        if (decimal.Round(precioUnitario, 2) != precioUnitario)
        {
            throw new BusinessRuleException(
                "compra_precio_invalido",
                "El precio unitario de compra no puede tener más de 2 decimales.");
        }

        return new CompraLinea
        {
            Id = Guid.NewGuid(),
            ProductoId = producto.Id,
            NombreProducto = producto.Nombre,
            TipoVenta = producto.TipoVenta,
            PrecioUnitario = precioUnitario,
            Cantidad = cantidad,
            EsCaja = esCaja,
            UnidadesPorCaja = unidadesCaja,
            Subtotal = Math.Round(precioUnitario * cantidad, 2, MidpointRounding.AwayFromZero)
        };
    }

    internal void AsignarCompra(Guid compraId)
    {
        CompraId = compraId;
    }
}
