namespace Despensa.Application.Stock;

public enum TipoAjusteStock
{
    Entrada = 1,
    Salida = 2,
    Merma = 3,
    Conteo = 4
}

public sealed record MovimientoStockListado(
    Guid Id,
    DateTime FechaUtc,
    Guid ProductoId,
    string Producto,
    Despensa.Domain.Stock.TipoMovimientoStock Tipo,
    decimal Cantidad,
    string Motivo,
    Guid? VentaId,
    Guid? CompraId);

public sealed record ResumenStockHoy(
    int MovimientosHoy,
    decimal EntradasHoy,
    decimal SalidasHoy);
