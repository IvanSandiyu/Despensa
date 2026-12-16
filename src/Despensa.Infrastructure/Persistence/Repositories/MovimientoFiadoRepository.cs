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

    public async Task AgregarAsync(MovimientoFiado movimiento, CancellationToken cancellationToken = default)
    {
        await _dbContext.MovimientosFiado.AddAsync(movimiento, cancellationToken);
    }
}
