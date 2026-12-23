using Despensa.Domain.Fiado;

namespace Despensa.Application.Common.Interfaces;

public interface IClienteFiadoRepository
{
    Task<IReadOnlyList<ClienteFiado>> ListarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClienteFiado>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task<ClienteFiado?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    Task AgregarAsync(ClienteFiado cliente, CancellationToken cancellationToken = default);
}
