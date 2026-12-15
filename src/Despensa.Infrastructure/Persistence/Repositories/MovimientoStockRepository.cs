using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Stock;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class MovimientoStockRepository : IMovimientoStockRepository
{
    private readonly DespensaDbContext _dbContext;

    public MovimientoStockRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AgregarAsync(MovimientoStock movimiento, CancellationToken cancellationToken = default)
    {
        await _dbContext.MovimientosStock.AddAsync(movimiento, cancellationToken);
    }
}
