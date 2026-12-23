using Despensa.Domain.Compras;

namespace Despensa.Application.Common.Interfaces;

public interface ICompraRepository
{
    Task<IReadOnlyList<Compra>> ListarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Compra>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task<Compra?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AgregarAsync(Compra compra, CancellationToken cancellationToken = default);
}
