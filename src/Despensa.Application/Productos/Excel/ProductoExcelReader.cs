using System.Globalization;
using ClosedXML.Excel;
using Despensa.Domain.Productos;

namespace Despensa.Application.Productos.Excel;

public sealed class ProductoExcelReader : IProductoExcelReader
{
    private const int MaxFilasPorHoja = 5000;
    private const int MaxColumnasPorHoja = 80;
    private const int MaxErroresDetallados = 200;
    private const int FilasParaDetectarProducto = 30;

    private static readonly HashSet<string> CabecerasProducto = new(StringComparer.Ordinal)
    {
        "producto", "productos", "descripcion", "articulo", "detalle"
    };

    private static readonly HashSet<string> CabecerasPublico = new(StringComparer.Ordinal)
    {
        "public", "publico", "publi", "publ", "pub", "preciopublico", "preciopublic",
        "publicoventa", "precioventa", "preciovta", "pvp"
    };

    private static readonly HashSet<string> CabecerasPublicoSugerido = new(StringComparer.Ordinal)
    {
        "sugerido", "sugerida"
    };

    private static readonly HashSet<string> CabecerasCostoUnitario = new(StringComparer.Ordinal)
    {
        "punit", "puni", "pu", "pun", "punitario", "preciounitario", "precunit",
        "precunitario", "precuni", "cosuni", "costounitario", "pfina",
        "pruni", "preciouni", "preciou", "costo"
    };

    private static readonly HashSet<string> CabecerasCosto = new(StringComparer.Ordinal)
    {
        "prec", "precio", "siniva", "prfin", "neto", "importe"
    };

    private static readonly HashSet<string> CabecerasCodigoProveedor = new(StringComparer.Ordinal)
    {
        "n", "na", "no", "nro", "num", "numero", "cod", "codigo", "codigoarticulo",
        "codigoproveedor", "codart", "codigodeproveedor", "referencia", "ref"
    };

    private static readonly HashSet<string> CabecerasProveedor = new(StringComparer.Ordinal)
    {
        "proveedor", "distribuidora", "distribuidor"
    };

    private static readonly HashSet<string> EtiquetasResumen = new(StringComparer.Ordinal)
    {
        "total", "subtotal", "percepcion", "percepciondgr", "impint", "percdgr",
        "iva", "siniva", "cant", "punit", "precio", "publico", "public", "producto"
    };

    private sealed record CabeceraBloque(
        int Fila,
        int ColumnaProducto,
        int? ColumnaCodigoProveedor,
        int? ColumnaCosto,
        int ColumnaPublico,
        int? ColumnaProveedor);

    public LecturaExcelProductos Leer(Stream archivo)
    {
        if (archivo is null)
        {
            throw new InvalidDataException("No se recibió el archivo Excel.");
        }

        Stream streamLectura = archivo;
        MemoryStream? copia = null;
        if (!archivo.CanSeek)
        {
            copia = new MemoryStream();
            archivo.CopyTo(copia);
            copia.Position = 0;
            streamLectura = copia;
        }
        else
        {
            archivo.Position = 0;
        }

        try
        {
            using var workbook = new XLWorkbook(streamLectura);
            return LeerWorkbook(workbook);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            throw new InvalidDataException("El archivo no es un Excel .xlsx válido o está dañado.", ex);
        }
        finally
        {
            copia?.Dispose();
        }
    }

    private static LecturaExcelProductos LeerWorkbook(XLWorkbook workbook)
    {
        var filas = new List<ProductoExcelFila>();
        var errores = new List<ProductoExcelError>();
        var hojasOmitidas = new List<string>();
        var omitidasSinPrecio = 0;
        var omitidasInvalidas = 0;

        foreach (var hoja in workbook.Worksheets)
        {
            var nombreHoja = hoja.Name.Trim();
            if (nombreHoja.Length < 2)
            {
                hojasOmitidas.Add(hoja.Name);
                continue;
            }

            var rangoUsado = hoja.RangeUsed(XLCellsUsedOptions.Contents);
            if (rangoUsado is null)
            {
                hojasOmitidas.Add(nombreHoja);
                continue;
            }

            var primeraFila = rangoUsado.RangeAddress.FirstAddress.RowNumber;
            var ultimaFila = Math.Min(rangoUsado.RangeAddress.LastAddress.RowNumber, MaxFilasPorHoja);
            var primeraColumna = rangoUsado.RangeAddress.FirstAddress.ColumnNumber;
            var ultimaColumna = Math.Min(rangoUsado.RangeAddress.LastAddress.ColumnNumber, MaxColumnasPorHoja);

            if (ultimaFila < primeraFila || ultimaColumna < primeraColumna)
            {
                hojasOmitidas.Add(nombreHoja);
                continue;
            }

            var valores = new XLCellValue[ultimaFila + 1, ultimaColumna + 1];
            for (var fila = primeraFila; fila <= ultimaFila; fila++)
            {
                for (var columna = primeraColumna; columna <= ultimaColumna; columna++)
                {
                    var celda = hoja.Cell(fila, columna);
                    valores[fila, columna] = celda.HasFormula ? celda.CachedValue : celda.Value;
                }
            }

            CabeceraBloque? bloque = null;
            var filasValidasHoja = 0;
            var detectoAlgunaCabecera = false;
            var esHojaCatalogo = ProductoExcelNormalizacion.NormalizarHeader(nombreHoja) == "catalogo";

            for (var fila = primeraFila; fila <= ultimaFila; fila++)
            {
                var cabecera = DetectarCabecera(valores, fila, primeraColumna, ultimaColumna, ultimaFila);
                if (cabecera is not null)
                {
                    bloque = cabecera;
                    detectoAlgunaCabecera = true;
                    continue;
                }

                if (bloque is null)
                {
                    continue;
                }

                if (EsTituloSeccion(hoja, valores, fila, bloque, primeraColumna, ultimaColumna, nombreHoja))
                {
                    // La hoja contiene una única tabla principal; las secciones que
                    // aparecen debajo corresponden a otras listas o proveedores.
                    break;
                }

                var valorProducto = valores[fila, bloque.ColumnaProducto];
                if (!valorProducto.IsText)
                {
                    continue;
                }

                var nombre = ProductoExcelNormalizacion.LimpiarNombre(valorProducto.GetText());
                if (nombre.Length == 0)
                {
                    continue;
                }

                if (EtiquetasResumen.Contains(ProductoExcelNormalizacion.NormalizarHeader(nombre)))
                {
                    continue;
                }

                if (nombre.Length < 2 || nombre.Length > Producto.NombreMaxLength)
                {
                    omitidasInvalidas++;
                    AgregarError(errores, nombreHoja, fila,
                        $"El nombre del producto debe tener entre 2 y {Producto.NombreMaxLength} caracteres.");
                    continue;
                }

                var valorPublico = valores[fila, bloque.ColumnaPublico];
                if (!TryObtenerDecimal(valorPublico, out var precioPublico) || precioPublico <= 0)
                {
                    omitidasSinPrecio++;
                    continue;
                }

                precioPublico = decimal.Round(precioPublico, 2, MidpointRounding.AwayFromZero);
                if (precioPublico <= 0)
                {
                    omitidasSinPrecio++;
                    continue;
                }

                if (precioPublico > Producto.PrecioMaximo)
                {
                    omitidasInvalidas++;
                    AgregarError(errores, nombreHoja, fila,
                        $"El precio al público supera el máximo permitido ({Producto.PrecioMaximo:N2}).");
                    continue;
                }

                decimal? precioCosto = null;
                if (bloque.ColumnaCosto.HasValue &&
                    TryObtenerDecimal(valores[fila, bloque.ColumnaCosto.Value], out var costoCandidato) &&
                    costoCandidato >= 0)
                {
                    var costoRedondeado = decimal.Round(costoCandidato, 2, MidpointRounding.AwayFromZero);
                    if (costoRedondeado <= Producto.PrecioMaximo)
                    {
                        precioCosto = costoRedondeado;
                    }
                }

                string? codigoProveedor = null;
                if (bloque.ColumnaCodigoProveedor.HasValue)
                {
                    codigoProveedor = ObtenerTexto(valores[fila, bloque.ColumnaCodigoProveedor.Value]);
                    if (codigoProveedor.Length == 0)
                    {
                        codigoProveedor = null;
                    }
                    else if (codigoProveedor.Length > Producto.CodigoProveedorMaxLength)
                    {
                        codigoProveedor = codigoProveedor[..Producto.CodigoProveedorMaxLength];
                    }
                }

                string? proveedor;
                if (bloque.ColumnaProveedor.HasValue)
                {
                    var proveedorTexto = ObtenerTexto(valores[fila, bloque.ColumnaProveedor.Value]);
                    proveedor = proveedorTexto.Length == 0 ? null : proveedorTexto;
                }
                else
                {
                    proveedor = nombreHoja;
                }

                if (proveedor is not null)
                {
                    proveedor = ProductoExcelNormalizacion.LimpiarNombre(proveedor);
                    if (proveedor.Length == 0)
                    {
                        proveedor = esHojaCatalogo ? null : nombreHoja;
                    }
                    else if (proveedor.Length < 2 || proveedor.Length > 120)
                    {
                        omitidasInvalidas++;
                        AgregarError(errores, nombreHoja, fila,
                            "El nombre del proveedor debe tener entre 2 y 120 caracteres.");
                        continue;
                    }
                }

                filas.Add(new ProductoExcelFila(
                    proveedor,
                    nombreHoja,
                    fila,
                    codigoProveedor,
                    nombre,
                    precioCosto,
                    precioPublico));
                filasValidasHoja++;
            }

            if (!detectoAlgunaCabecera || filasValidasHoja == 0)
            {
                hojasOmitidas.Add(nombreHoja);
            }
        }

        return new LecturaExcelProductos(
            filas,
            omitidasSinPrecio,
            omitidasInvalidas,
            hojasOmitidas,
            errores);
    }

    private static CabeceraBloque? DetectarCabecera(
        XLCellValue[,] valores,
        int fila,
        int primeraColumna,
        int ultimaColumna,
        int ultimaFila)
    {
        var headers = new string[ultimaColumna + 1];
        for (var columna = primeraColumna; columna <= ultimaColumna; columna++)
        {
            headers[columna] = ProductoExcelNormalizacion.NormalizarHeader(valores[fila, columna].IsText
                ? valores[fila, columna].GetText()
                : ObtenerTexto(valores[fila, columna]));
        }

        var columnaPublico = BuscarColumna(headers, primeraColumna, ultimaColumna, CabecerasPublico);
        var esSugerido = false;

        if (columnaPublico is null)
        {
            var columnaSugerido = BuscarColumna(headers, primeraColumna, ultimaColumna, CabecerasPublicoSugerido);
            var tieneCosto = BuscarColumna(headers, primeraColumna, ultimaColumna, CabecerasCostoUnitario) is not null ||
                             BuscarColumna(headers, primeraColumna, ultimaColumna, CabecerasCosto) is not null;
            if (columnaSugerido is not null && tieneCosto)
            {
                columnaPublico = columnaSugerido;
                esSugerido = true;
            }
        }

        if (columnaPublico is null)
        {
            return null;
        }

        var columnaCodigo = BuscarColumna(headers, primeraColumna, columnaPublico.Value - 1, CabecerasCodigoProveedor);
        var columnaProveedor = BuscarColumna(headers, primeraColumna, ultimaColumna, CabecerasProveedor);

        var columnaProducto = BuscarColumna(headers, primeraColumna, columnaPublico.Value - 1, CabecerasProducto);
        if (columnaProducto is null)
        {
            columnaProducto = BuscarColumna(headers, columnaPublico.Value + 1, ultimaColumna, CabecerasProducto);
        }

        if (columnaProducto is null)
        {
            columnaProducto = InferirColumnaProducto(
                valores,
                fila,
                primeraColumna,
                columnaPublico.Value - 1,
                ultimaFila,
                headers,
                columnaCodigo,
                columnaProveedor);
        }

        if (columnaProducto is null)
        {
            return null;
        }

        var columnaCostoUnitario = BuscarColumnaExcluyendo(
            headers,
            primeraColumna,
            ultimaColumna,
            CabecerasCostoUnitario,
            columnaProducto.Value,
            columnaPublico.Value,
            columnaCodigo,
            columnaProveedor);

        var columnaCosto = columnaCostoUnitario ?? BuscarColumnaExcluyendo(
            headers,
            primeraColumna,
            ultimaColumna,
            CabecerasCosto,
            columnaProducto.Value,
            columnaPublico.Value,
            columnaCodigo,
            columnaProveedor);

        if (columnaCosto is null && !esSugerido && columnaProducto == columnaPublico)
        {
            return null;
        }

        if (columnaCosto is null && columnaCodigo is null && columnaProducto is null)
        {
            return null;
        }

        // Una fila con solo un encabezado aislado (por ejemplo "Producto") no inicia un bloque.
        var encabezadosReconocidos = 0;
        for (var columna = primeraColumna; columna <= ultimaColumna; columna++)
        {
            var header = headers[columna];
            if (header.Length == 0)
            {
                continue;
            }

            if (CabecerasProducto.Contains(header) ||
                CabecerasPublico.Contains(header) ||
                CabecerasPublicoSugerido.Contains(header) ||
                CabecerasCostoUnitario.Contains(header) ||
                CabecerasCosto.Contains(header) ||
                CabecerasCodigoProveedor.Contains(header) ||
                CabecerasProveedor.Contains(header))
            {
                encabezadosReconocidos++;
            }
        }

        if (encabezadosReconocidos < 2)
        {
            return null;
        }

        return new CabeceraBloque(
            fila,
            columnaProducto.Value,
            columnaCodigo,
            columnaCosto,
            columnaPublico.Value,
            columnaProveedor);
    }

    private static bool EsTituloSeccion(
        IXLWorksheet hoja,
        XLCellValue[,] valores,
        int fila,
        CabeceraBloque bloque,
        int primeraColumna,
        int ultimaColumna,
        string nombreHoja)
    {
        var ultimaColumnaBloque = bloque.ColumnaProducto;
        ultimaColumnaBloque = Math.Max(ultimaColumnaBloque, bloque.ColumnaPublico);
        if (bloque.ColumnaCodigoProveedor.HasValue)
        {
            ultimaColumnaBloque = Math.Max(ultimaColumnaBloque, bloque.ColumnaCodigoProveedor.Value);
        }
        if (bloque.ColumnaCosto.HasValue)
        {
            ultimaColumnaBloque = Math.Max(ultimaColumnaBloque, bloque.ColumnaCosto.Value);
        }
        if (bloque.ColumnaProveedor.HasValue)
        {
            ultimaColumnaBloque = Math.Max(ultimaColumnaBloque, bloque.ColumnaProveedor.Value);
        }

        var hasta = Math.Min(ultimaColumna, ultimaColumnaBloque);
        if (hasta < primeraColumna)
        {
            return false;
        }

        var hayNumeros = false;
        var hayMergeAncho = false;
        string? textoNegrita = null;

        for (var columna = primeraColumna; columna <= hasta; columna++)
        {
            var valor = valores[fila, columna];
            if (valor.IsNumber)
            {
                hayNumeros = true;
                break;
            }

            var celda = hoja.Cell(fila, columna);
            if (celda.IsMerged())
            {
                var rango = celda.MergedRange();
                if (rango.RangeAddress.FirstAddress.RowNumber == fila &&
                    rango.RangeAddress.LastAddress.ColumnNumber > rango.RangeAddress.FirstAddress.ColumnNumber)
                {
                    hayMergeAncho = true;
                }
            }

            if (textoNegrita is null && valor.IsText && celda.Style.Font.Bold)
            {
                var texto = ProductoExcelNormalizacion.LimpiarNombre(valor.GetText());
                if (texto.Length > 0)
                {
                    textoNegrita = texto;
                }
            }
        }

        if (hayNumeros)
        {
            return false;
        }

        if (hayMergeAncho)
        {
            return true;
        }

        if (textoNegrita is null || textoNegrita.Any(char.IsDigit))
        {
            return false;
        }

        // Un título sin combinar (por ejemplo "EL CICLON") se reconoce solo si
        // coincide con el nombre de la hoja; así no se confunde con una fila de
        // producto escrita en negrita o con una nota de contacto.
        var tituloNormalizado = ProductoExcelNormalizacion.NormalizarHeader(textoNegrita);
        var hojaNormalizada = ProductoExcelNormalizacion.NormalizarHeader(nombreHoja);
        return tituloNormalizado.Length > 0 &&
               hojaNormalizada.Contains(tituloNormalizado, StringComparison.Ordinal);
    }

    private static int? InferirColumnaProducto(
        XLCellValue[,] valores,
        int filaCabecera,
        int primeraColumna,
        int ultimaColumna,
        int ultimaFila,
        string[] headers,
        int? columnaCodigo,
        int? columnaProveedor)
    {
        if (ultimaColumna < primeraColumna)
        {
            return null;
        }

        var fin = Math.Min(ultimaFila, filaCabecera + FilasParaDetectarProducto);
        int? mejorColumna = null;
        var mejorCantidadTexto = 0;

        for (var columna = primeraColumna; columna <= ultimaColumna; columna++)
        {
            if (columna == columnaCodigo || columna == columnaProveedor)
            {
                continue;
            }

            var header = headers[columna];
            if (header.Length > 0 &&
                (CabecerasCostoUnitario.Contains(header) || CabecerasCosto.Contains(header) ||
                 CabecerasPublico.Contains(header) || CabecerasCodigoProveedor.Contains(header)))
            {
                continue;
            }

            var cantidadTexto = 0;
            var cantidadNumeros = 0;

            for (var fila = filaCabecera + 1; fila <= fin; fila++)
            {
                var valor = valores[fila, columna];
                if (valor.IsBlank)
                {
                    continue;
                }

                if (valor.IsNumber)
                {
                    cantidadNumeros++;
                    continue;
                }

                if (!valor.IsText)
                {
                    continue;
                }

                var texto = ProductoExcelNormalizacion.LimpiarNombre(valor.GetText());
                if (texto.Length == 0)
                {
                    continue;
                }

                var normalizado = ProductoExcelNormalizacion.NormalizarHeader(texto);
                if (EtiquetasResumen.Contains(normalizado) ||
                    CabecerasProducto.Contains(normalizado) ||
                    CabecerasPublico.Contains(normalizado) ||
                    CabecerasCostoUnitario.Contains(normalizado) ||
                    CabecerasCosto.Contains(normalizado))
                {
                    continue;
                }

                cantidadTexto++;
            }

            if (cantidadTexto > 0 && cantidadTexto >= cantidadNumeros && cantidadTexto > mejorCantidadTexto)
            {
                mejorColumna = columna;
                mejorCantidadTexto = cantidadTexto;
            }
        }

        return mejorColumna;
    }

    private static int? BuscarColumna(
        string[] headers,
        int desde,
        int hasta,
        HashSet<string> nombres)
    {
        if (desde < 1 || hasta < desde)
        {
            return null;
        }

        for (var columna = desde; columna <= hasta && columna < headers.Length; columna++)
        {
            if (nombres.Contains(headers[columna]))
            {
                return columna;
            }
        }

        return null;
    }

    private static int? BuscarColumnaExcluyendo(
        string[] headers,
        int desde,
        int hasta,
        HashSet<string> nombres,
        int columnaProducto,
        int columnaPublico,
        int? columnaCodigo,
        int? columnaProveedor)
    {
        if (desde < 1 || hasta < desde)
        {
            return null;
        }

        for (var columna = desde; columna <= hasta && columna < headers.Length; columna++)
        {
            if (columna == columnaProducto ||
                columna == columnaPublico ||
                columna == columnaCodigo ||
                columna == columnaProveedor)
            {
                continue;
            }

            if (nombres.Contains(headers[columna]))
            {
                return columna;
            }
        }

        return null;
    }

    private static bool TryObtenerDecimal(XLCellValue valor, out decimal numero)
    {
        numero = 0m;

        if (valor.IsNumber)
        {
            try
            {
                numero = Convert.ToDecimal(valor.GetNumber(), CultureInfo.InvariantCulture);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        if (valor.IsText)
        {
            return ProductoExcelNormalizacion.TryParseDecimal(valor.GetText(), out numero);
        }

        return false;
    }

    private static string ObtenerTexto(XLCellValue valor)
    {
        if (valor.IsBlank)
        {
            return string.Empty;
        }

        if (valor.IsText)
        {
            return ProductoExcelNormalizacion.LimpiarNombre(valor.GetText());
        }

        if (valor.IsNumber)
        {
            var numero = valor.GetNumber();
            if (Math.Abs(numero % 1) < 1e-9 && Math.Abs(numero) < 1e15)
            {
                return ((long)Math.Round(numero)).ToString(CultureInfo.InvariantCulture);
            }

            return numero.ToString("G15", CultureInfo.InvariantCulture);
        }

        if (valor.IsBoolean)
        {
            return valor.GetBoolean() ? "TRUE" : "FALSE";
        }

        return string.Empty;
    }

    private static void AgregarError(
        List<ProductoExcelError> errores,
        string hoja,
        int fila,
        string mensaje)
    {
        if (errores.Count < MaxErroresDetallados)
        {
            errores.Add(new ProductoExcelError(hoja, fila, mensaje));
        }
    }
}
