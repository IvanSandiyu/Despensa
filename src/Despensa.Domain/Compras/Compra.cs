using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Compras;

public sealed class Compra
{
    public const int ComprobanteMaxLength = 80;
    public const decimal TotalMaximo = 99_999_999_999.99m;

    public Guid Id { get; private set; }
    public int Numero { get; private set; }
    public DateTime FechaUtc { get; private set; }
    public Guid ProveedorId { get; private set; }
    public string? Comprobante { get; private set; }
    public EstadoCompra Estado { get; private set; }
    public decimal Total { get; private set; }
    public decimal CantidadItems { get; private set; }
    public DateTime? FechaRecepcionUtc { get; private set; }
    public List<CompraLinea> Lineas { get; private set; } = new();

    private Compra()
    {
    }

    public sealed record Item(
        Producto Producto,
        decimal Cantidad,
        decimal PrecioUnitario,
        bool EsCaja = false,
        int? UnidadesPorCaja = null);

    public static Compra Crear(
        Guid proveedorId,
        string? comprobante,
        IReadOnlyList<(Producto Producto, decimal Cantidad, decimal PrecioUnitario)> items,
        DateTime? fechaUtc = null)
    {
        var itemsConCaja = items is null
            ? new List<Item>()
            : items.Select(item => new Item(item.Producto, item.Cantidad, item.PrecioUnitario)).ToList();

        return Crear(proveedorId, comprobante, itemsConCaja, fechaUtc);
    }

    public static Compra Crear(
        Guid proveedorId,
        string? comprobante,
        IReadOnlyList<Item> items,
        DateTime? fechaUtc = null)
    {
        if (proveedorId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "compra_proveedor_invalido",
                "El proveedor de la compra es obligatorio.");
        }

        var comprobanteNormalizado = (comprobante ?? string.Empty).Trim();
        if (comprobanteNormalizado.Length == 0)
        {
            comprobanteNormalizado = null;
        }

        if (comprobanteNormalizado is not null && comprobanteNormalizado.Length > ComprobanteMaxLength)
        {
            throw new BusinessRuleException(
                "compra_comprobante_invalido",
                $"El comprobante no puede superar los {ComprobanteMaxLength} caracteres.");
        }

        if (items is null || items.Count == 0)
        {
            throw new BusinessRuleException(
                "compra_sin_lineas",
                "La compra debe incluir al menos un producto.");
        }

        var productosComprados = new HashSet<Guid>();
        var lineas = new List<CompraLinea>(items.Count);

        foreach (var item in items)
        {
            if (item.Producto is null)
            {
                throw new BusinessRuleException(
                    "compra_producto_no_encontrado",
                    "Uno de los productos de la compra no existe.");
            }

            if (!productosComprados.Add(item.Producto.Id))
            {
                throw new BusinessRuleException(
                    "compra_producto_duplicado",
                    $"El producto '{item.Producto.Nombre}' está repetido en la compra. Unificá la cantidad en una sola línea.");
            }

            lineas.Add(CompraLinea.Crear(
                item.Producto,
                item.Cantidad,
                item.PrecioUnitario,
                item.EsCaja,
                item.UnidadesPorCaja));
        }

        var total = lineas.Sum(linea => linea.Subtotal);
        if (total > TotalMaximo)
        {
            throw new BusinessRuleException(
                "compra_total_invalido",
                "El total de la compra supera el máximo permitido.");
        }

        var compra = new Compra
        {
            Id = Guid.NewGuid(),
            FechaUtc = fechaUtc ?? DateTime.UtcNow,
            ProveedorId = proveedorId,
            Comprobante = comprobanteNormalizado,
            Estado = EstadoCompra.Pendiente,
            Total = total,
            CantidadItems = lineas.Sum(linea => linea.CantidadEnUnidades)
        };

        foreach (var linea in lineas)
        {
            linea.AsignarCompra(compra.Id);
            compra.Lineas.Add(linea);
        }

        return compra;
    }

    /// <summary>
    /// Marca la compra como recibida. El ingreso de stock y los movimientos los coordina
    /// el caso de uso de recepción junto con este cambio de estado.
    /// </summary>
    public void Recibir(DateTime? fechaUtc = null)
    {
        if (Estado == EstadoCompra.Recibida)
        {
            throw new BusinessRuleException(
                "compra_ya_recibida",
                "La compra ya fue recibida.");
        }

        Estado = EstadoCompra.Recibida;
        FechaRecepcionUtc = fechaUtc ?? DateTime.UtcNow;
    }
}
