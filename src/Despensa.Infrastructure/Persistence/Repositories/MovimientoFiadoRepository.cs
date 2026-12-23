using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Fiado;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class MovimientoFiadoRepository : IMovimientoFiadoRepository
{
    private readonly DespensaDbContext _dbContext;

    public MovimientoFiadoRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MovimientoFiado>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MovimientosFiado
            .AsNoTracking()
            .OrderByDescending(x => x.FechaUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Application.Fiado.MovimientoFiadoListado>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await (
                from movimiento in _dbContext.MovimientosFiado.AsNoTracking()
                join cliente in _dbContext.ClientesFiado.AsNoTracking()
                    on movimiento.ClienteFiadoId equals cliente.Id
                orderby movimiento.FechaUtc descending, movimiento.Id descending
                select new Application.Fiado.MovimientoFiadoListado(
                    movimiento.Id,
                    movimiento.ClienteFiadoId,
                    cliente.Nombre,
                    movimiento.VentaId,
                    movimiento.Tipo,
                    movimiento.Monto,
                    movimiento.FechaUtc))
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MovimientosFiado.AsNoTracking().CountAsync(cancellationToken);
    }

    public async Task AgregarAsync(MovimientoFiado movimiento, CancellationToken cancellationToken = default)
    {
        await _dbContext.MovimientosFiado.AddAsync(movimiento, cancellationToken);
    }
}
