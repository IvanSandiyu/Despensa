using Despensa.Domain.Ventas;

namespace Despensa.Application.Common.Interfaces;

public interface IVentaRepository
{
    Task<IReadOnlyList<Venta>> ListarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Venta>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task<Venta?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AgregarAsync(Venta venta, CancellationToken cancellationToken = default);
}
