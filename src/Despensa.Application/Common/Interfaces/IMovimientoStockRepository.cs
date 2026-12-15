using Despensa.Domain.Stock;

namespace Despensa.Application.Common.Interfaces;

public interface IMovimientoStockRepository
{
    Task AgregarAsync(MovimientoStock movimiento, CancellationToken cancellationToken = default);
}
