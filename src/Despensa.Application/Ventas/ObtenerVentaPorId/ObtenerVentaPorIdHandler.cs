using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;

namespace Despensa.Application.Ventas.ObtenerVentaPorId;

public sealed class ObtenerVentaPorIdHandler
{
    private readonly IVentaRepository _ventaRepository;

    public ObtenerVentaPorIdHandler(IVentaRepository ventaRepository)
    {
        _ventaRepository = ventaRepository;
    }

    public async Task<VentaResponse> HandleAsync(
        ObtenerVentaPorIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Id == Guid.Empty)
        {
            throw new BusinessRuleException("validation_error", "El identificador de la venta es obligatorio.");
        }

        var venta = await _ventaRepository.ObtenerPorIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("Venta", query.Id);

        return VentaResponse.Desde(venta);
    }
}
