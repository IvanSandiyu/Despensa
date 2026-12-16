using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;

namespace Despensa.Application.Ventas;

public sealed record VentaLineaResponse(
    Guid ProductoId,
    string NombreProducto,
    TipoVenta TipoVenta,
    decimal PrecioUnitario,
    decimal Cantidad,
    decimal Subtotal);

public sealed record VentaResponse(
    Guid Id,
    int Numero,
    string NumeroComprobante,
    DateTime FechaUtc,
    string Cliente,
    Guid? ClienteFiadoId,
    MedioPago MedioPago,
    EstadoVenta Estado,
    decimal Total,
    decimal CantidadItems,
    DateTime? FechaAnulacionUtc,
    IReadOnlyList<VentaLineaResponse> Lineas)
{
    public static VentaResponse Desde(Venta venta)
    {
        return new VentaResponse(
            venta.Id,
            venta.Numero,
            $"V-{venta.Numero:D6}",
            venta.FechaUtc,
            venta.Cliente,
            venta.ClienteFiadoId,
            venta.MedioPago,
            venta.Estado,
            venta.Total,
            venta.CantidadItems,
            venta.FechaAnulacionUtc,
            venta.Lineas
                .Select(linea => new VentaLineaResponse(
                    linea.ProductoId,
                    linea.NombreProducto,
                    linea.TipoVenta,
                    linea.PrecioUnitario,
                    linea.Cantidad,
                    linea.Subtotal))
                .ToList());
    }
}
