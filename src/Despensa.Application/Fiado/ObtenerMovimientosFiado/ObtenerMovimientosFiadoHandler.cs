using Despensa.Application.Common;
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

    public async Task<PaginaResultado<MovimientoFiadoResponse>> HandlePaginadoAsync(
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var movimientos = await _movimientoFiadoRepository.ListarPaginadoAsync(
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _movimientoFiadoRepository.ContarAsync(cancellationToken);

        var items = movimientos
            .Select(movimiento => new MovimientoFiadoResponse(
                movimiento.Id,
                movimiento.ClienteFiadoId,
                movimiento.ClienteNombre,
                movimiento.VentaId,
                movimiento.Tipo,
                movimiento.Monto,
                movimiento.FechaUtc))
            .ToList();

        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }
}
