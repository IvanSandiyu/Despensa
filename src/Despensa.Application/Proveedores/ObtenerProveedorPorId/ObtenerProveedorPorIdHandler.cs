using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;

namespace Despensa.Application.Proveedores.ObtenerProveedorPorId;

public sealed class ObtenerProveedorPorIdHandler
{
    private readonly IProveedorRepository _proveedorRepository;

    public ObtenerProveedorPorIdHandler(IProveedorRepository proveedorRepository)
    {
        _proveedorRepository = proveedorRepository;
    }

    public async Task<ProveedorResponse> HandleAsync(
        ObtenerProveedorPorIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Id == Guid.Empty)
        {
            throw new BusinessRuleException("validation_error", "El identificador del proveedor es obligatorio.");
        }

        var proveedor = await _proveedorRepository.ObtenerPorIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("Proveedor", query.Id);

        return ProveedorResponse.Desde(proveedor);
    }
}
