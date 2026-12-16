using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Fiado.ObtenerMovimientosFiado;

public sealed class ObtenerMovimientosFiadoHandler
{
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository;
    private readonly IClienteFiadoRepository _clienteFiadoRepository;

    public ObtenerMovimientosFiadoHandler(
        IMovimientoFiadoRepository movimientoFiadoRepository,
        IClienteFiadoRepository clienteFiadoRepository)
    {
        _movimientoFiadoRepository = movimientoFiadoRepository;
        _clienteFiadoRepository = clienteFiadoRepository;
    }

    public async Task<IReadOnlyList<MovimientoFiadoResponse>> HandleAsync(
        ObtenerMovimientosFiadoQuery query,
        CancellationToken cancellationToken = default)
    {
        var movimientos = await _movimientoFiadoRepository.ListarAsync(cancellationToken);
        var clientes = await _clienteFiadoRepository.ListarAsync(cancellationToken);
        var clientesPorId = clientes.ToDictionary(cliente => cliente.Id, cliente => cliente.Nombre);

        return movimientos
            .Select(movimiento => MovimientoFiadoResponse.Desde(
                movimiento,
                clientesPorId.TryGetValue(movimiento.ClienteFiadoId, out var nombre) ? nombre : "Cliente"))
            .ToList();
    }
}
