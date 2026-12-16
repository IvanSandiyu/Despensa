using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Fiado.ObtenerClientesFiado;

public sealed class ObtenerClientesFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;

    public ObtenerClientesFiadoHandler(IClienteFiadoRepository clienteFiadoRepository)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
    }

    public async Task<IReadOnlyList<ClienteFiadoResponse>> HandleAsync(
        ObtenerClientesFiadoQuery query,
        CancellationToken cancellationToken = default)
    {
        var clientes = await _clienteFiadoRepository.ListarAsync(cancellationToken);
        return clientes.Select(ClienteFiadoResponse.Desde).ToList();
    }
}
