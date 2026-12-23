using Despensa.Application.Common;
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

    public async Task<PaginaResultado<CompraResponse>> HandlePaginadoAsync(
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var compras = await _compraRepository.ListarPaginadoAsync(
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _compraRepository.ContarAsync(cancellationToken);

        var proveedorIds = compras.Select(compra => compra.ProveedorId).Distinct().ToList();
        var proveedores = await _proveedorRepository.ObtenerPorIdsAsync(proveedorIds, cancellationToken);
        var proveedoresPorId = proveedores.ToDictionary(proveedor => proveedor.Id, proveedor => proveedor.Nombre);

        var items = compras
            .Select(compra => CompraResponse.Desde(
                compra,
                proveedoresPorId.TryGetValue(compra.ProveedorId, out var nombre) ? nombre : string.Empty))
            .ToList();

        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }
}
