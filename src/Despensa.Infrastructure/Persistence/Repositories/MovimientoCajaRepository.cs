using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class MovimientoCajaRepository : IMovimientoCajaRepository
{
    private readonly DespensaDbContext _dbContext;

    public MovimientoCajaRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AgregarAsync(MovimientoCaja movimiento, CancellationToken cancellationToken = default)
    {
        await _dbContext.MovimientosCaja.AddAsync(movimiento, cancellationToken);
    }
}
