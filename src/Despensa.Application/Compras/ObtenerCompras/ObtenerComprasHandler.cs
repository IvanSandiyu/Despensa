using Despensa.Application.Common.Interfaces;

namespace Despensa.Application.Compras.ObtenerCompras;

public sealed class ObtenerComprasHandler
{
    private readonly ICompraRepository _compraRepository;
    private readonly IProveedorRepository _proveedorRepository;

    public ObtenerComprasHandler(
        ICompraRepository compraRepository,
        IProveedorRepository proveedorRepository)
    {
        _compraRepository = compraRepository;
        _proveedorRepository = proveedorRepository;
    }

    public async Task<IReadOnlyList<CompraResponse>> HandleAsync(
        ObtenerComprasQuery query,
        CancellationToken cancellationToken = default)
    {
        var compras = await _compraRepository.ListarAsync(cancellationToken);
        var proveedores = await _proveedorRepository.ListarAsync(cancellationToken);
        var proveedoresPorId = proveedores.ToDictionary(proveedor => proveedor.Id, proveedor => proveedor.Nombre);

        return compras
            .Select(compra => CompraResponse.Desde(
                compra,
                proveedoresPorId.TryGetValue(compra.ProveedorId, out var nombre) ? nombre : string.Empty))
            .ToList();
    }
}
