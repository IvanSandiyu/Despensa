using Despensa.Application.Reportes.ObtenerResumenNegocio;

namespace Despensa.Application.Common.Interfaces;

/// <summary>
/// Consultas de solo lectura para el resumen del negocio. Cada método devuelve datos ya
/// agregados o acotados desde SQL, sin materializar tablas completas.
/// </summary>
public interface IResumenNegocioRepository
{
    Task<VentasResumenResponse> ObtenerVentasAsync(
        DateTime inicioHoyUtc,
        DateTime finHoyUtc,
        DateTime inicioSemanaUtc,
        DateTime inicioMesUtc,
        CancellationToken cancellationToken = default);

    Task<InventarioResumenResponse> ObtenerInventarioAsync(CancellationToken cancellationToken = default);

    Task<FiadoResumenResponse> ObtenerFiadoAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VentaMedioPagoResumenResponse>> ObtenerVentasPorMedioPagoAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VentaDiariaResumenResponse>> ObtenerVentasDiariasAsync(
        DateTime inicioSemanaUtc,
        DateTime finHoyUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductoVendidoResumenResponse>> ObtenerProductosMasVendidosAsync(
        int cantidad,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductoBajoStockResumenResponse>> ObtenerProductosBajoStockAsync(
        int cantidad,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VentaRecienteResumenResponse>> ObtenerVentasRecientesAsync(
        int cantidad,
        CancellationToken cancellationToken = default);
}
