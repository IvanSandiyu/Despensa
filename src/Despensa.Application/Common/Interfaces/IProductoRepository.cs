using Despensa.Domain.Productos;

namespace Despensa.Application.Common.Interfaces;

public interface IProductoRepository
{
    Task<IReadOnlyList<Producto>> ListarAsync(
        string? busqueda,
        string? categoria,
        bool soloBajoStock,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Producto>> ListarPaginadoAsync(
        string? busqueda,
        string? categoria,
        bool soloBajoStock,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(
        string? busqueda,
        string? categoria,
        bool soloBajoStock,
        CancellationToken cancellationToken = default);

    Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoBarrasAsync(
        string codigoBarras,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Producto>> ListarTodosParaImportarAsync(CancellationToken cancellationToken = default);

    Task AgregarAsync(Producto producto, CancellationToken cancellationToken = default);
}
