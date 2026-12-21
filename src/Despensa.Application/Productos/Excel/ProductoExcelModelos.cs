using Despensa.Domain.Productos;

namespace Despensa.Application.Productos.Excel;

public sealed record ProductoExcelFila(
    string? Proveedor,
    string Hoja,
    int Fila,
    string? CodigoProveedor,
    string Nombre,
    decimal? PrecioCosto,
    decimal PrecioPublico);

public sealed record ProductoExcelError(
    string Hoja,
    int Fila,
    string Mensaje);

public sealed record LecturaExcelProductos(
    IReadOnlyList<ProductoExcelFila> Filas,
    int FilasOmitidasSinPrecio,
    int FilasOmitidasInvalidas,
    IReadOnlyList<string> HojasOmitidas,
    IReadOnlyList<ProductoExcelError> Errores);

public sealed record ProductoExportacionExcel(
    string? Proveedor,
    string? CodigoProveedor,
    string Nombre,
    string? CodigoBarras,
    string Categoria,
    decimal? PrecioCosto,
    decimal PrecioVenta,
    TipoVenta TipoVenta,
    decimal Stock,
    decimal StockMinimo,
    bool Activo);

public sealed record ArchivoExcelGenerado(
    byte[] Contenido,
    string NombreArchivo);

public interface IProductoExcelReader
{
    LecturaExcelProductos Leer(Stream archivo);
}

public interface IProductoExcelWriter
{
    ArchivoExcelGenerado Generar(
        IReadOnlyList<ProductoExportacionExcel> productos,
        DateOnly fecha);
}
