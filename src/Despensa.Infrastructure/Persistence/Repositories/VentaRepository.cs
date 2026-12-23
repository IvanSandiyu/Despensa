using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class VentaRepository : IVentaRepository
{
    private readonly DespensaDbContext _dbContext;

    public VentaRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Venta>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ventas
            .AsNoTracking()
            .Include(x => x.Lineas)
            .OrderByDescending(x => x.FechaUtc)
            .ThenByDescending(x => x.Numero)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Venta>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ventas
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
        return await _dbContext.Ventas.AsNoTracking().CountAsync(cancellationToken);
    }

    public async Task<Venta?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ventas
            .Include(x => x.Lineas)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task AgregarAsync(Venta venta, CancellationToken cancellationToken = default)
    {
        await _dbContext.Ventas.AddAsync(venta, cancellationToken);
    }
}
