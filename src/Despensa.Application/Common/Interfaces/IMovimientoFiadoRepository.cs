using Despensa.Domain.Fiado;

namespace Despensa.Application.Common.Interfaces;

public interface IMovimientoFiadoRepository
{
    Task<IReadOnlyList<MovimientoFiado>> ListarAsync(CancellationToken cancellationToken = default);

    Task AgregarAsync(MovimientoFiado movimiento, CancellationToken cancellationToken = default);
}
