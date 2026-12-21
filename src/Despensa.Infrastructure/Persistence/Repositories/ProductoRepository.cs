using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class ProductoRepository : IProductoRepository
{
    private readonly DespensaDbContext _dbContext;

    public ProductoRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(
        string? busqueda,
        string? categoria,
        bool soloBajoStock,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Producto> query = _dbContext.Productos
            .AsNoTracking()
            .Include(x => x.Proveedor);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim();
            query = query.Where(x =>
                x.Nombre.Contains(termino) ||
                (x.CodigoBarras != null && x.CodigoBarras.Contains(termino)));
        }

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            var categoriaNormalizada = categoria.Trim();
            query = query.Where(x => x.Categoria == categoriaNormalizada);
        }

        if (soloBajoStock)
        {
            query = query.Where(x => x.StockActual <= x.StockMinimo);
        }

        return await query
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Productos
            .Include(x => x.Proveedor)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Producto>> ListarTodosParaImportarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Productos
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idsLista = ids.Distinct().ToList();

        if (idsLista.Count == 0)
        {
            return Array.Empty<Producto>();
        }

        return await _dbContext.Productos
            .Where(x => idsLista.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExisteCodigoBarrasAsync(
        string codigoBarras,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Productos.AsNoTracking()
            .Where(x => x.CodigoBarras != null && x.CodigoBarras == codigoBarras);

        if (excluirId.HasValue)
        {
            var idExcluido = excluirId.Value;
            query = query.Where(x => x.Id != idExcluido);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AgregarAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        await _dbContext.Productos.AddAsync(producto, cancellationToken);
    }
}
