using Despensa.Domain.Fiado;

namespace Despensa.Application.Common.Interfaces;

public interface IMovimientoFiadoRepository
{
    Task<IReadOnlyList<MovimientoFiado>> ListarAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Fiado.MovimientoFiadoListado>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<int> ContarAsync(CancellationToken cancellationToken = default);

    Task AgregarAsync(MovimientoFiado movimiento, CancellationToken cancellationToken = default);
}
