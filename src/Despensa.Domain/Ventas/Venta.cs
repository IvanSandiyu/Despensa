using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Ventas;

public sealed class Venta
{
    public const int ClienteMaxLength = 150;
    public const string ClienteConsumidorFinal = "Consumidor final";

    public Guid Id { get; private set; }
    public int Numero { get; private set; }
    public DateTime FechaUtc { get; private set; }
    public string Cliente { get; private set; } = string.Empty;
    public Guid? ClienteFiadoId { get; private set; }
    public MedioPago MedioPago { get; private set; }
    public EstadoVenta Estado { get; private set; }
    public decimal Total { get; private set; }
    public decimal CantidadItems { get; private set; }
    public DateTime? FechaAnulacionUtc { get; private set; }
    public List<VentaLinea> Lineas { get; private set; } = new();

    private Venta()
    {
    }

    public static Venta Crear(
        string? cliente,
        MedioPago medioPago,
        IReadOnlyList<(Producto Producto, decimal Cantidad)> items,
        DateTime? fechaUtc = null,
        Guid? clienteFiadoId = null)
    {
        if (!Enum.IsDefined(medioPago))
        {
            throw new BusinessRuleException(
                "venta_medio_pago_invalido",
                "El medio de pago debe ser Efectivo, Tarjeta, Transferencia o Fiado.");
        }

        if (items is null || items.Count == 0)
        {
            throw new BusinessRuleException(
                "venta_sin_lineas",
                "La venta debe incluir al menos un producto.");
        }

        if (clienteFiadoId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "venta_cliente_fiado_requerido",
                "Para una venta fiada tenés que seleccionar un cliente registrado.");
        }

        if (medioPago != MedioPago.Fiado && clienteFiadoId.HasValue)
        {
            throw new BusinessRuleException(
                "venta_cliente_fiado_invalido",
                "Solo las ventas fiadas pueden asociarse a una cuenta corriente.");
        }

        var clienteNormalizado = NormalizarCliente(cliente, medioPago, clienteFiadoId);
        var ahora = fechaUtc ?? DateTime.UtcNow;

        var productosVendidos = new HashSet<Guid>();
        var lineas = new List<VentaLinea>(items.Count);

        // Primero se validan y construyen todas las líneas sin tocar el stock. Si una línea
        // falla, la venta no deja productos descontados parcialmente.
        foreach (var item in items)
        {
            if (item.Producto is null)
            {
                throw new BusinessRuleException(
                    "venta_producto_no_encontrado",
                    "Uno de los productos de la venta no existe.");
            }

            if (!productosVendidos.Add(item.Producto.Id))
            {
                throw new BusinessRuleException(
                    "venta_producto_duplicado",
                    $"El producto '{item.Producto.Nombre}' está repetido en la venta. Unificá la cantidad en una sola línea.");
            }

            lineas.Add(VentaLinea.Crear(item.Producto, item.Cantidad));
        }

        // Recién con todas las líneas validadas se descuenta el stock de cada producto.
        foreach (var item in items)
        {
            item.Producto.DescontarStock(item.Cantidad);
        }

        var venta = new Venta
        {
            Id = Guid.NewGuid(),
            FechaUtc = ahora,
            Cliente = clienteNormalizado,
            ClienteFiadoId = clienteFiadoId,
            MedioPago = medioPago,
            Estado = EstadoVenta.Cobrada,
            Total = lineas.Sum(linea => linea.Subtotal),
            CantidadItems = lineas.Sum(linea => linea.Cantidad)
        };

        foreach (var linea in lineas)
        {
            linea.AsignarVenta(venta.Id);
            venta.Lineas.Add(linea);
        }

        return venta;
    }

    /// <summary>
    /// Anula la venta sin eliminarla del historial. El reintegro de stock y el movimiento
    /// de caja los coordina el caso de uso de anulación junto con este cambio de estado.
    /// </summary>
    public void Anular(DateTime? fechaUtc = null)
    {
        if (Estado == EstadoVenta.Anulada)
        {
            throw new BusinessRuleException(
                "venta_ya_anulada",
                "La venta ya está anulada.");
        }

        Estado = EstadoVenta.Anulada;
        FechaAnulacionUtc = fechaUtc ?? DateTime.UtcNow;
    }

    private static string NormalizarCliente(string? cliente, MedioPago medioPago, Guid? clienteFiadoId)
    {
        var clienteNormalizado = (cliente ?? string.Empty).Trim();

        if (clienteNormalizado.Length == 0)
        {
            clienteNormalizado = ClienteConsumidorFinal;
        }

        if (clienteNormalizado.Length > ClienteMaxLength)
        {
            throw new BusinessRuleException(
                "venta_cliente_invalido",
                $"El nombre del cliente no puede superar los {ClienteMaxLength} caracteres.");
        }

        if (medioPago == MedioPago.Fiado &&
            string.Equals(clienteNormalizado, ClienteConsumidorFinal, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                "venta_cliente_fiado_requerido",
                "Para una venta fiada tenés que indicar un cliente registrado.");
        }

        if (medioPago == MedioPago.Fiado && !clienteFiadoId.HasValue)
        {
            throw new BusinessRuleException(
                "venta_cliente_fiado_requerido",
                "Para una venta fiada tenés que seleccionar un cliente registrado.");
        }

        return clienteNormalizado;
    }
}
