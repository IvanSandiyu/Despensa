using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Ventas.ObtenerVentas;

public sealed class ObtenerVentasHandler
{
    private readonly IVentaRepository _ventaRepository;

    public ObtenerVentasHandler(IVentaRepository ventaRepository)
    {
        _ventaRepository = ventaRepository;
    }

    public async Task<IReadOnlyList<VentaResponse>> HandleAsync(
        ObtenerVentasQuery query,
        CancellationToken cancellationToken = default)
    {
        var ventas = await _ventaRepository.ListarAsync(cancellationToken);
        return ventas.Select(VentaResponse.Desde).ToList();
    }
}
