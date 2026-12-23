using Despensa.Application.Stock;
using Despensa.Domain.Stock;

namespace Despensa.Application.Common.Interfaces;

public interface IMovimientoStockRepository
{
    Task AgregarAsync(MovimientoStock movimiento, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MovimientoStockListado>> ListarAsync(
        string? busqueda,
        TipoMovimientoStock? tipo,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(
        string? busqueda,
        TipoMovimientoStock? tipo,
        CancellationToken cancellationToken = default);

    Task<ResumenStockHoy> ObtenerResumenHoyAsync(
        DateTime inicioHoyUtc,
        DateTime finHoyUtc,
        CancellationToken cancellationToken = default);
}
