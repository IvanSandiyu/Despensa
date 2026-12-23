using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Reportes.ObtenerResumenNegocio;

public sealed class ObtenerResumenNegocioHandler
{
    private const int CantidadProductosMasVendidos = 5;
    private const int CantidadProductosBajoStock = 8;
    private const int CantidadVentasRecientes = 8;

    private readonly IResumenNegocioRepository _resumenRepository;
    private readonly TimeProvider _timeProvider;

    public ObtenerResumenNegocioHandler(
        IResumenNegocioRepository resumenRepository,
        TimeProvider timeProvider)
    {
        _resumenRepository = resumenRepository;
        _timeProvider = timeProvider;
    }

    public async Task<ResumenNegocioResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var ahoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // Los cortes de día/semana/mes se calculan en hora local argentina y se convierten
        // a UTC para consultar las fechas guardadas en la base.
        var hoyLocal = TiempoArgentina.AObtenerFechaLocal(ahoraUtc);
        var inicioHoyUtc = TiempoArgentina.InicioDelDiaUtc(hoyLocal);
        var finHoyUtc = TiempoArgentina.FinDelDiaUtc(hoyLocal);

        var inicioSemanaLocal = hoyLocal.AddDays(-6);
        var inicioSemanaUtc = TiempoArgentina.InicioDelDiaUtc(inicioSemanaLocal);
        var inicioMesLocal = new DateOnly(hoyLocal.Year, hoyLocal.Month, 1);
        var inicioMesUtc = TiempoArgentina.InicioDelDiaUtc(inicioMesLocal);

        var ventasResumen = await _resumenRepository.ObtenerVentasAsync(
            inicioHoyUtc,
            finHoyUtc,
            inicioSemanaUtc,
            inicioMesUtc,
            cancellationToken);

        var inventario = await _resumenRepository.ObtenerInventarioAsync(cancellationToken);
        var fiado = await _resumenRepository.ObtenerFiadoAsync(cancellationToken);

        var porMedioPago = await _resumenRepository.ObtenerVentasPorMedioPagoAsync(cancellationToken);

        var ventasPorDia = (await _resumenRepository.ObtenerVentasDiariasAsync(
                inicioSemanaUtc,
                finHoyUtc,
                cancellationToken))
            .ToDictionary(dia => dia.Fecha);

        var ultimos7Dias = Enumerable.Range(0, 7)
            .Select(offset => inicioSemanaLocal.AddDays(offset))
            .Select(fecha =>
            {
                ventasPorDia.TryGetValue(fecha, out var dia);
                return new VentaDiariaResumenResponse(
                    fecha,
                    dia?.Cantidad ?? 0,
                    dia?.Total ?? 0m);
            })
            .ToList();

        var productosMasVendidos = await _resumenRepository.ObtenerProductosMasVendidosAsync(
            CantidadProductosMasVendidos,
            cancellationToken);

        var bajoStock = await _resumenRepository.ObtenerProductosBajoStockAsync(
            CantidadProductosBajoStock,
            cancellationToken);

        var ventasRecientes = await _resumenRepository.ObtenerVentasRecientesAsync(
            CantidadVentasRecientes,
            cancellationToken);

        return new ResumenNegocioResponse(
            ahoraUtc,
            ventasResumen,
            inventario,
            fiado,
            porMedioPago,
            ultimos7Dias,
            productosMasVendidos,
            bajoStock,
            ventasRecientes);
    }
}
