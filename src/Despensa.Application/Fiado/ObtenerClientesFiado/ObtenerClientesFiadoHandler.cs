using Despensa.Application.Common;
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

    public async Task<PaginaResultado<ClienteFiadoResponse>> HandlePaginadoAsync(
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var clientes = await _clienteFiadoRepository.ListarPaginadoAsync(
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _clienteFiadoRepository.ContarAsync(cancellationToken);

        var items = clientes.Select(ClienteFiadoResponse.Desde).ToList();
        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }
}
