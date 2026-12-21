using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.Excel;

namespace Despensa.Application.Productos.ExportarExcel;

public sealed class ExportarProductosExcelHandler
{
    private readonly IProductoRepository _productoRepository;
    private readonly IProductoExcelWriter _excelWriter;

    public ExportarProductosExcelHandler(
        IProductoRepository productoRepository,
        IProductoExcelWriter excelWriter)
    {
        _productoRepository = productoRepository;
        _excelWriter = excelWriter;
    }

    public async Task<ArchivoExcelGenerado> HandleAsync(CancellationToken cancellationToken = default)
    {
        var productos = await _productoRepository.ListarAsync(
            null,
            null,
            false,
            cancellationToken);

        var exportacion = productos
            .Select(producto => new ProductoExportacionExcel(
                producto.Proveedor?.Nombre,
                producto.CodigoProveedor,
                producto.Nombre,
                producto.CodigoBarras,
                producto.Categoria,
                producto.PrecioCosto,
                producto.PrecioVenta,
                producto.TipoVenta,
                producto.StockActual,
                producto.StockMinimo,
                producto.Activo))
            .ToList();

        return _excelWriter.Generar(exportacion, DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
