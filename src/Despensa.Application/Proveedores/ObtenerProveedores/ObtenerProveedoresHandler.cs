using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Proveedores.ObtenerProveedores;

public sealed class ObtenerProveedoresHandler
{
    private readonly IProveedorRepository _proveedorRepository;

    public ObtenerProveedoresHandler(IProveedorRepository proveedorRepository)
    {
        _proveedorRepository = proveedorRepository;
    }

    public async Task<IReadOnlyList<ProveedorResponse>> HandleAsync(
        ObtenerProveedoresQuery query,
        CancellationToken cancellationToken = default)
    {
        var proveedores = await _proveedorRepository.ListarAsync(cancellationToken);
        return proveedores.Select(ProveedorResponse.Desde).ToList();
    }
}
