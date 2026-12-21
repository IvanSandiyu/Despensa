namespace Despensa.Application.Compras.CrearCompra;

public sealed record CrearCompraLinea(
    Guid ProductoId,
    decimal Cantidad,
    decimal PrecioUnitario,
    bool EsCaja = false);

public sealed record CrearCompraCommand(
    Guid ProveedorId,
    string? Comprobante,
    List<CrearCompraLinea> Lineas,
    bool RecibirAhora = false);
