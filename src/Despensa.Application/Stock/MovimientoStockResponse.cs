using Despensa.Domain.Stock;

namespace Despensa.Application.Stock;

public sealed record MovimientoStockResponse(
    Guid Id,
    DateTime FechaUtc,
    Guid ProductoId,
    string Producto,
    string Tipo,
    decimal Cantidad,
    string Motivo,
    string Origen)
{
    public static MovimientoStockResponse Desde(
        Guid id,
        DateTime fechaUtc,
        Guid productoId,
        string producto,
        TipoMovimientoStock tipo,
        decimal cantidad,
        string motivo,
        Guid? ventaId,
        Guid? compraId)
    {
        return new MovimientoStockResponse(
            id,
            fechaUtc,
            productoId,
            producto,
            tipo == TipoMovimientoStock.Ajuste ? "Conteo" : tipo.ToString(),
            cantidad,
            motivo,
            ventaId.HasValue ? "Venta" : compraId.HasValue ? "Compra" : "Manual");
    }
}
