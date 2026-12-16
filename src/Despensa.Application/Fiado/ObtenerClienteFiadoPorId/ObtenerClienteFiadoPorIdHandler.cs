using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;

namespace Despensa.Application.Fiado.ObtenerClienteFiadoPorId;

public sealed class ObtenerClienteFiadoPorIdHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;

    public ObtenerClienteFiadoPorIdHandler(IClienteFiadoRepository clienteFiadoRepository)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
    }

    public async Task<ClienteFiadoResponse> HandleAsync(
        ObtenerClienteFiadoPorIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Id == Guid.Empty)
        {
            throw new BusinessRuleException("validation_error", "El identificador del cliente es obligatorio.");
        }

        var cliente = await _clienteFiadoRepository.ObtenerPorIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("ClienteFiado", query.Id);

        return ClienteFiadoResponse.Desde(cliente);
    }
}
