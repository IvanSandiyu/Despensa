using Despensa.Domain.Compras;
using Despensa.Domain.Productos;

namespace Despensa.Application.Compras;

public sealed record CompraLineaResponse(
    Guid ProductoId,
    string NombreProducto,
    TipoVenta TipoVenta,
    decimal PrecioUnitario,
    decimal Cantidad,
    bool EsCaja,
    int? UnidadesPorCaja,
    decimal CantidadEnUnidades,
    decimal Subtotal);

public sealed record CompraResponse(
    Guid Id,
    int Numero,
    string NumeroInterno,
    DateTime FechaUtc,
    Guid ProveedorId,
    string ProveedorNombre,
    string? Comprobante,
    EstadoCompra Estado,
    decimal Total,
    decimal CantidadItems,
    DateTime? FechaRecepcionUtc,
    IReadOnlyList<CompraLineaResponse> Lineas)
{
    public static CompraResponse Desde(Compra compra, string proveedorNombre)
    {
        return new CompraResponse(
            compra.Id,
            compra.Numero,
            $"C-{compra.Numero:D6}",
            compra.FechaUtc,
            compra.ProveedorId,
            proveedorNombre,
            compra.Comprobante,
            compra.Estado,
            compra.Total,
            compra.CantidadItems,
            compra.FechaRecepcionUtc,
            compra.Lineas
                .Select(linea => new CompraLineaResponse(
                    linea.ProductoId,
                    linea.NombreProducto,
                    linea.TipoVenta,
                    linea.PrecioUnitario,
                    linea.Cantidad,
                    linea.EsCaja,
                    linea.UnidadesPorCaja,
                    linea.CantidadEnUnidades,
                    linea.Subtotal))
                .ToList());
    }
}
