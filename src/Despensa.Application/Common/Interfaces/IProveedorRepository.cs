using Despensa.Domain.Proveedores;

namespace Despensa.Application.Common.Interfaces;

public interface IProveedorRepository
{
    Task<IReadOnlyList<Proveedor>> ListarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Proveedor>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Proveedor>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<Proveedor?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    Task AgregarAsync(Proveedor proveedor, CancellationToken cancellationToken = default);
}
