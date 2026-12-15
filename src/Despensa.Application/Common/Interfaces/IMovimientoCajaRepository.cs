using Despensa.Domain.Caja;

namespace Despensa.Application.Common.Interfaces;

public interface IMovimientoCajaRepository
{
    Task AgregarAsync(MovimientoCaja movimiento, CancellationToken cancellationToken = default);
}
