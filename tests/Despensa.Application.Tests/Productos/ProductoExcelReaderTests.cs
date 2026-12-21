using System.Text;
using ClosedXML.Excel;
using Despensa.Application.Productos.Excel;

namespace Despensa.Application.Tests.Productos;

public class ProductoExcelReaderTests
{
    private static Stream CrearXlsx(Action<XLWorkbook> configurar)
    {
        using var workbook = new XLWorkbook();
        configurar(workbook);

        using var memoria = new MemoryStream();
        workbook.SaveAs(memoria);
        return new MemoryStream(memoria.ToArray());
    }

    [Fact]
    public void Leer_ParsaColumnasEstandarRedondeaYOmiteFilasSinPrecioOInvalidas()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("BICHY - FENIX");
            hoja.Cell(1, 1).Value = "BICHY - FENIX Miercoles";

            string[] headers = ["Nº", "Producto", "Prec.", "Uni.", "P. unit.", "%", "Publi."];
            for (var i = 0; i < headers.Length; i++)
            {
                hoja.Cell(2, i + 1).Value = headers[i];
            }

            hoja.Cell(3, 1).Value = 12;
            hoja.Cell(3, 2).Value = "  AGUA MINERAL   AXIS x 500cc.  ";
            hoja.Cell(3, 3).Value = 500m;
            hoja.Cell(3, 5).Value = 15.066m;
            hoja.Cell(3, 7).Value = 21.095m;

            hoja.Cell(4, 2).Value = "SIN PRECIO";
            hoja.Cell(4, 5).Value = 10m;
            hoja.Cell(4, 7).Value = 0m;

            hoja.Cell(5, 2).Value = "TOTAL";
            hoja.Cell(5, 7).Value = 100m;

            hoja.Cell(6, 2).Value = "X";
            hoja.Cell(6, 7).Value = 10m;

            hoja.Cell(7, 1).Value = "ABC-12";
            hoja.Cell(7, 2).Value = "CODIGO PRUEBA";
            hoja.Cell(7, 3).Value = 800m;
            hoja.Cell(7, 5).Value = 1.239m;
            hoja.Cell(7, 7).Value = 3.456m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        Assert.Equal(2, lectura.Filas.Count);

        var primera = lectura.Filas[0];
        Assert.Equal("BICHY - FENIX", primera.Proveedor);
        Assert.Equal("BICHY - FENIX", primera.Hoja);
        Assert.Equal(3, primera.Fila);
        Assert.Equal("12", primera.CodigoProveedor);
        Assert.Equal("AGUA MINERAL AXIS x 500cc.", primera.Nombre);
        Assert.Equal(15.07m, primera.PrecioCosto);
        Assert.Equal(21.10m, primera.PrecioPublico);

        var segunda = lectura.Filas[1];
        Assert.Equal("ABC-12", segunda.CodigoProveedor);
        Assert.Equal("CODIGO PRUEBA", segunda.Nombre);
        Assert.Equal(1.24m, segunda.PrecioCosto);
        Assert.Equal(3.46m, segunda.PrecioPublico);

        Assert.Equal(1, lectura.FilasOmitidasSinPrecio);
        Assert.Equal(1, lectura.FilasOmitidasInvalidas);
        var error = Assert.Single(lectura.Errores);
        Assert.Equal(6, error.Fila);
        Assert.Equal("BICHY - FENIX", error.Hoja);
        Assert.Contains("nombre", error.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(lectura.HojasOmitidas);
    }

    [Fact]
    public void Leer_IgnoraTablaLateralEnLaMismaFilaDeCabecera()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("LATERAL");
            hoja.Cell(1, 1).Value = "LATERAL";

            hoja.Cell(2, 1).Value = "Nº";
            hoja.Cell(2, 2).Value = "Producto";
            hoja.Cell(2, 3).Value = "Prec.";
            hoja.Cell(2, 4).Value = "P. unit.";
            hoja.Cell(2, 6).Value = "Publi.";

            hoja.Cell(2, 11).Value = "Producto";
            hoja.Cell(2, 12).Value = "P. unit.";
            hoja.Cell(2, 13).Value = "Publico";

            hoja.Cell(3, 2).Value = "PRODUCTO PRINCIPAL";
            hoja.Cell(3, 4).Value = 100m;
            hoja.Cell(3, 6).Value = 150m;
            hoja.Cell(3, 11).Value = "BOLSA LATERAL";
            hoja.Cell(3, 12).Value = 200m;
            hoja.Cell(3, 13).Value = 300m;

            hoja.Cell(4, 11).Value = "SOLO LATERAL";
            hoja.Cell(4, 12).Value = 10m;
            hoja.Cell(4, 13).Value = 20m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        var fila = Assert.Single(lectura.Filas);
        Assert.Equal("PRODUCTO PRINCIPAL", fila.Nombre);
        Assert.Equal(100m, fila.PrecioCosto);
        Assert.Equal(150m, fila.PrecioPublico);
        Assert.DoesNotContain(lectura.Filas, f => f.Nombre.Contains("LATERAL", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, lectura.FilasOmitidasInvalidas);
    }

    [Fact]
    public void Leer_SinColumnaProducto_InfierelaColumnaDeTextoALaIzquierda()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("TREGAR");
            hoja.Cell(1, 1).Value = "TREGAR WENER DISTRIBUCIONES Miercoles";
            hoja.Cell(2, 2).Value = "Sin IVA";
            hoja.Cell(2, 3).Value = "IVA";
            hoja.Cell(2, 6).Value = "P Fina";
            hoja.Cell(2, 7).Value = "%";
            hoja.Cell(2, 8).Value = "Publico";

            hoja.Cell(3, 1).Value = "CREMA DE LECHE TREGAR x 200g.";
            hoja.Cell(3, 2).Value = 1148.79m;
            hoja.Cell(3, 6).Value = 1390.0359m;
            hoja.Cell(3, 8).Value = 2085.05385m;

            hoja.Cell(4, 1).Value = "SIN PRECIO";
            hoja.Cell(4, 6).Value = 10m;
            hoja.Cell(4, 8).Value = 0m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        var fila = Assert.Single(lectura.Filas);
        Assert.Equal("TREGAR", fila.Proveedor);
        Assert.Equal("CREMA DE LECHE TREGAR x 200g.", fila.Nombre);
        Assert.Equal(1390.04m, fila.PrecioCosto);
        Assert.Equal(2085.05m, fila.PrecioPublico);
        Assert.Equal(1, lectura.FilasOmitidasSinPrecio);
    }

    [Fact]
    public void Leer_ColumnaSugerido_SeUsaComoPrecioPublicoSiHayCosto()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("PERELSTEIN");
            hoja.Cell(1, 1).Value = "PERELSTEIN";
            hoja.Cell(2, 1).Value = "Nº";
            hoja.Cell(2, 2).Value = "Producto";
            hoja.Cell(2, 3).Value = "P. uni.";
            hoja.Cell(2, 4).Value = "Cant";
            hoja.Cell(2, 11).Value = "Sugerido";

            hoja.Cell(3, 2).Value = "MARLBORO CRAFTED RED COMUN";
            hoja.Cell(3, 3).Value = 660.17m;
            hoja.Cell(3, 11).Value = 3650m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        var fila = Assert.Single(lectura.Filas);
        Assert.Equal("MARLBORO CRAFTED RED COMUN", fila.Nombre);
        Assert.Equal(660.17m, fila.PrecioCosto);
        Assert.Equal(3650m, fila.PrecioPublico);
    }

    [Fact]
    public void Leer_HojasSinDatosUHojaSoloConCabecera_LasMarcaComoOmitidas()
    {
        using var archivo = CrearXlsx(wb =>
        {
            wb.Worksheets.Add("Vacia");
            var hoja = wb.Worksheets.Add("Solo cabecera");
            hoja.Cell(1, 1).Value = "Nº";
            hoja.Cell(1, 2).Value = "Producto";
            hoja.Cell(1, 4).Value = "Publico";
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        Assert.Empty(lectura.Filas);
        Assert.Contains("Vacia", lectura.HojasOmitidas);
        Assert.Contains("Solo cabecera", lectura.HojasOmitidas);
    }

    [Fact]
    public void Leer_TituloDeSeccionCombinado_IgnoraLasSeccionesInferiores()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("GUADALUPE");
            hoja.Cell(1, 1).Value = "GUADALUPE";
            hoja.Cell(2, 1).Value = "Nº";
            hoja.Cell(2, 2).Value = "Producto";
            hoja.Cell(2, 3).Value = "Prec.";
            hoja.Cell(2, 5).Value = "P. unit.";
            hoja.Cell(2, 7).Value = "Public.";

            hoja.Cell(3, 2).Value = "PRODUCTO PRINCIPAL";
            hoja.Cell(3, 3).Value = 100m;
            hoja.Cell(3, 5).Value = 100m;
            hoja.Cell(3, 7).Value = 150m;

            hoja.Range(4, 2, 4, 7).Merge();
            hoja.Cell(4, 2).Value = "GAINZA - NADIA 156204357";
            hoja.Range(4, 1, 4, 7).Style.Font.Bold = true;

            hoja.Cell(5, 2).Value = "PRODUCTO DE OTRA SECCION";
            hoja.Cell(5, 3).Value = 200m;
            hoja.Cell(5, 7).Value = 300m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        var fila = Assert.Single(lectura.Filas);
        Assert.Equal("PRODUCTO PRINCIPAL", fila.Nombre);
        Assert.Equal(150m, fila.PrecioPublico);
    }

    [Fact]
    public void Leer_TituloDeSeccionSinCombinar_CoincideConElNombreDeLaHojaYCortaLaTabla()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("EL CICLON - BOLSAS");
            hoja.Cell(1, 1).Value = "LOS LIMONES";
            hoja.Cell(2, 1).Value = "Nº";
            hoja.Cell(2, 2).Value = "Producto";
            hoja.Cell(2, 3).Value = "Prec.";
            hoja.Cell(2, 5).Value = "P. unit.";
            hoja.Cell(2, 7).Value = "Publi.";

            hoja.Cell(3, 2).Value = "GASEOSA PRINCIPAL";
            hoja.Cell(3, 5).Value = 100m;
            hoja.Cell(3, 7).Value = 150m;

            hoja.Cell(4, 2).Value = "EL CICLON";
            hoja.Cell(4, 2).Style.Font.Bold = true;

            hoja.Cell(5, 2).Value = "BOLSA DE OTRA SECCION";
            hoja.Cell(5, 5).Value = 125m;
            hoja.Cell(5, 7).Value = 175m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        var fila = Assert.Single(lectura.Filas);
        Assert.Equal("GASEOSA PRINCIPAL", fila.Nombre);
    }

    [Fact]
    public void Leer_FilasDeSoloTextoONegritaConTelefono_NoCortanLaTablaPrincipal()
    {
        using var archivo = CrearXlsx(wb =>
        {
            var hoja = wb.Worksheets.Add("GRANJA del CAMPO");
            hoja.Cell(1, 1).Value = "GRANJA DEL CAMPO";
            hoja.Cell(2, 1).Value = "Nº";
            hoja.Cell(2, 2).Value = "Producto";
            hoja.Cell(2, 3).Value = "Prec.";
            hoja.Cell(2, 5).Value = "P. unit.";
            hoja.Cell(2, 7).Value = "Publi.";

            hoja.Cell(3, 2).Value = "PRIMER PRODUCTO";
            hoja.Cell(3, 5).Value = 100m;
            hoja.Cell(3, 7).Value = 150m;

            hoja.Cell(4, 2).Value = "FIDEO";
            hoja.Cell(5, 2).Value = "156115156 Alfredo";
            hoja.Cell(5, 2).Style.Font.Bold = true;

            hoja.Cell(6, 2).Value = "PRODUCTO FINAL";
            hoja.Cell(6, 5).Value = 200m;
            hoja.Cell(6, 7).Value = 300m;
        });

        var lectura = new ProductoExcelReader().Leer(archivo);

        Assert.Equal(2, lectura.Filas.Count);
        Assert.Equal("PRIMER PRODUCTO", lectura.Filas[0].Nombre);
        Assert.Equal("PRODUCTO FINAL", lectura.Filas[1].Nombre);
        Assert.Equal(2, lectura.FilasOmitidasSinPrecio);
        Assert.Equal(0, lectura.FilasOmitidasInvalidas);
    }

    [Fact]
    public void Leer_ArchivoInvalido_LanzaInvalidDataException()
    {
        using var invalido = new MemoryStream(Encoding.UTF8.GetBytes("esto no es un excel"));

        Assert.Throws<InvalidDataException>(() => new ProductoExcelReader().Leer(invalido));
        Assert.Throws<InvalidDataException>(() => new ProductoExcelReader().Leer(null!));
    }
}
