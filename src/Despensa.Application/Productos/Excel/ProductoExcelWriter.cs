using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace Despensa.Application.Productos.Excel;

public sealed class ProductoExcelWriter : IProductoExcelWriter
{
    private static readonly string[] ColumnasCatalogo =
    [
        "Proveedor", "N°", "Producto", "Costo", "Ganancia %", "Público",
        "Categoría", "Código de barras", "Forma de venta", "Stock", "Stock mínimo", "Estado"
    ];

    private static readonly string[] ColumnasProveedor =
    [
        "N°", "Producto", "Costo", "Ganancia %", "Público",
        "Categoría", "Código de barras", "Forma de venta", "Stock", "Stock mínimo", "Estado"
    ];

    private static readonly string[] ColumnasProveedorConProveedor =
    [
        "Proveedor", "N°", "Producto", "Costo", "Ganancia %", "Público",
        "Categoría", "Código de barras", "Forma de venta", "Stock", "Stock mínimo", "Estado"
    ];

    public ArchivoExcelGenerado Generar(
        IReadOnlyList<ProductoExportacionExcel> productos,
        DateOnly fecha)
    {
        using var workbook = new XLWorkbook();

        var catalogo = workbook.Worksheets.Add("Catálogo");
        EscribirHoja(catalogo, productos, ColumnasCatalogo, incluirProveedor: true);

        var nombresUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Catálogo" };

        var grupos = productos
            .Where(p => !string.IsNullOrWhiteSpace(p.Proveedor))
            .GroupBy(p => p.Proveedor!.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var grupo in grupos)
        {
            var nombreHoja = NombreHojaUnico(grupo.Key, nombresUsados);
            var hoja = workbook.Worksheets.Add(nombreHoja);
            var ordenados = grupo
                .OrderBy(p => p.Nombre, StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Si el nombre de la hoja debió recortarse o sanearse, se conserva el nombre
            // original del proveedor en una columna para que el archivo siga siendo reimportable.
            var necesitaColumnaProveedor = !string.Equals(nombreHoja, grupo.Key, StringComparison.Ordinal);
            var columnas = necesitaColumnaProveedor ? ColumnasProveedorConProveedor : ColumnasProveedor;

            EscribirHoja(hoja, ordenados, columnas, incluirProveedor: necesitaColumnaProveedor);
        }

        using var memoria = new MemoryStream();
        workbook.SaveAs(memoria);

        return new ArchivoExcelGenerado(
            memoria.ToArray(),
            $"productos-{fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.xlsx");
    }

    private static void EscribirHoja(
        IXLWorksheet hoja,
        IReadOnlyList<ProductoExportacionExcel> productos,
        string[] columnas,
        bool incluirProveedor)
    {
        for (var columna = 0; columna < columnas.Length; columna++)
        {
            hoja.Cell(1, columna + 1).Value = columnas[columna];
        }

        var Encabezado = hoja.Range(1, 1, 1, columnas.Length);
        Encabezado.Style.Font.Bold = true;
        Encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8E2D4");
        Encabezado.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        Encabezado.SetAutoFilter();

        var fila = 2;
        foreach (var producto in productos)
        {
            var columna = 1;

            if (incluirProveedor)
            {
                hoja.Cell(fila, columna++).Value = producto.Proveedor ?? string.Empty;
            }

            hoja.Cell(fila, columna++).Value = producto.CodigoProveedor ?? string.Empty;
            hoja.Cell(fila, columna++).Value = producto.Nombre;
            hoja.Cell(fila, columna++).Value = producto.PrecioCosto.HasValue
                ? producto.PrecioCosto.Value
                : Blank.Value;

            var margen = CalcularMargen(producto.PrecioCosto, producto.PrecioVenta);
            hoja.Cell(fila, columna++).Value = margen.HasValue ? margen.Value : Blank.Value;
            hoja.Cell(fila, columna++).Value = producto.PrecioVenta;
            hoja.Cell(fila, columna++).Value = producto.Categoria;
            hoja.Cell(fila, columna++).Value = producto.CodigoBarras ?? string.Empty;
            hoja.Cell(fila, columna++).Value = producto.TipoVenta == Domain.Productos.TipoVenta.Peso
                ? "Peso"
                : "Unidad";
            hoja.Cell(fila, columna++).Value = producto.Stock;
            hoja.Cell(fila, columna++).Value = producto.StockMinimo;
            hoja.Cell(fila, columna++).Value = producto.Activo ? "Activo" : "Inactivo";

            fila++;
        }

        var columnaCosto = incluirProveedor ? 4 : 3;
        var columnaMargen = columnaCosto + 1;
        var columnaPublico = columnaCosto + 2;
        var columnaStock = columnaPublico + 4;
        var columnaStockMinimo = columnaStock + 1;

        if (fila > 2)
        {
            hoja.Range(2, columnaCosto, fila - 1, columnaPublico)
                .Style.NumberFormat.Format = "#,##0.00";
            hoja.Range(2, columnaStock, fila - 1, columnaStockMinimo)
                .Style.NumberFormat.Format = "#,##0.###";
        }

        hoja.Column(1).Width = incluirProveedor ? 26 : 12;
        for (var columna = 1; columna <= columnas.Length; columna++)
        {
            hoja.Column(columna).AdjustToContents(1, Math.Min(fila, 500));
            if (hoja.Column(columna).Width > 48)
            {
                hoja.Column(columna).Width = 48;
            }
        }

        hoja.SheetView.FreezeRows(1);
    }

    private static decimal? CalcularMargen(decimal? costo, decimal precioVenta)
    {
        if (!costo.HasValue || costo.Value <= 0 || precioVenta <= 0)
        {
            return null;
        }

        return decimal.Round((precioVenta / costo.Value - 1m) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    private static string NombreHojaUnico(string proveedor, HashSet<string> usados)
    {
        var limpio = new StringBuilder(proveedor.Length);
        var caracteresInvalidos = new HashSet<char> { '[', ']', ':', '*', '?', '/', '\\' };

        foreach (var caracter in proveedor.Trim())
        {
            if (caracteresInvalidos.Contains(caracter) || char.IsControl(caracter))
            {
                limpio.Append(' ');
            }
            else
            {
                limpio.Append(caracter);
            }
        }

        var baseNombre = limpio.ToString().Trim();
        if (baseNombre.Length == 0)
        {
            baseNombre = "Proveedor";
        }

        if (baseNombre.Length > 31)
        {
            baseNombre = baseNombre[..31].TrimEnd();
        }

        var nombre = baseNombre;
        var sufijo = 2;
        while (!usados.Add(nombre))
        {
            var texto = $" ({sufijo})";
            var maxBase = 31 - texto.Length;
            var recorte = baseNombre.Length > maxBase ? baseNombre[..maxBase].TrimEnd() : baseNombre;
            nombre = $"{recorte}{texto}";
            sufijo++;
        }

        return nombre;
    }
}
