using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Compras;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class CompraRepository : ICompraRepository
{
    private readonly DespensaDbContext _dbContext;

    public CompraRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Compra>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Compras
            .AsNoTracking()
            .Include(x => x.Lineas)
            .OrderByDescending(x => x.FechaUtc)
            .ThenByDescending(x => x.Numero)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Compra>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Compras
            .AsNoTracking()
            .Include(x => x.Lineas)
            .OrderByDescending(x => x.FechaUtc)
            .ThenByDescending(x => x.Numero)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Compras.AsNoTracking().CountAsync(cancellationToken);
    }

    public async Task<Compra?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Compras
            .Include(x => x.Lineas)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AgregarAsync(Compra compra, CancellationToken cancellationToken = default)
    {
        await _dbContext.Compras.AddAsync(compra, cancellationToken);
    }
}
