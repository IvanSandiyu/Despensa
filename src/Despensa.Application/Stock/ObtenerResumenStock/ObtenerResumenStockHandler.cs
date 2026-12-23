using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Stock.ObtenerResumenStock;

public sealed class ObtenerResumenStockHandler
{
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly TimeProvider _timeProvider;

    public ObtenerResumenStockHandler(
        IMovimientoStockRepository movimientoStockRepository,
        TimeProvider timeProvider)
    {
        _movimientoStockRepository = movimientoStockRepository;
        _timeProvider = timeProvider;
    }

    public async Task<ResumenStockResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var ahoraUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var hoyLocal = TiempoArgentina.AObtenerFechaLocal(ahoraUtc);
        var inicioHoyUtc = TiempoArgentina.InicioDelDiaUtc(hoyLocal);
        var finHoyUtc = TiempoArgentina.FinDelDiaUtc(hoyLocal);

        var resumen = await _movimientoStockRepository.ObtenerResumenHoyAsync(
            inicioHoyUtc,
            finHoyUtc,
            cancellationToken);

        return new ResumenStockResponse(
            resumen.MovimientosHoy,
            resumen.EntradasHoy,
            resumen.SalidasHoy);
    }
}

public sealed record ResumenStockResponse(
    int MovimientosHoy,
    decimal EntradasHoy,
    decimal SalidasHoy);
