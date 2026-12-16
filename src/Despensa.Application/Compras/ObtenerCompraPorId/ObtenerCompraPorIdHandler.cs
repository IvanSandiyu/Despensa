using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;

namespace Despensa.Application.Compras.ObtenerCompraPorId;

public sealed class ObtenerCompraPorIdHandler
{
    private readonly ICompraRepository _compraRepository;
    private readonly IProveedorRepository _proveedorRepository;

    public ObtenerCompraPorIdHandler(
        ICompraRepository compraRepository,
        IProveedorRepository proveedorRepository)
    {
        _compraRepository = compraRepository;
        _proveedorRepository = proveedorRepository;
    }

    public async Task<CompraResponse> HandleAsync(
        ObtenerCompraPorIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Id == Guid.Empty)
        {
            throw new BusinessRuleException("validation_error", "El identificador de la compra es obligatorio.");
        }

        var compra = await _compraRepository.ObtenerPorIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("Compra", query.Id);
        var proveedor = await _proveedorRepository.ObtenerPorIdAsync(compra.ProveedorId, cancellationToken);

        return CompraResponse.Desde(compra, proveedor?.Nombre ?? string.Empty);
    }
}
