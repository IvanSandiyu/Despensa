using Despensa.Application.Common;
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

    public async Task<PaginaResultado<ProveedorResponse>> HandlePaginadoAsync(
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamanoNormalizado) = Paginacion.Normalizar(pagina, tamanoPagina);

        var proveedores = await _proveedorRepository.ListarPaginadoAsync(
            paginaNormalizada,
            tamanoNormalizado,
            cancellationToken);
        var total = await _proveedorRepository.ContarAsync(cancellationToken);

        var items = proveedores.Select(ProveedorResponse.Desde).ToList();
        return Paginacion.CrearResultado(items, total, paginaNormalizada, tamanoNormalizado);
    }
}
