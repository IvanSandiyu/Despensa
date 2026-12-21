using ClosedXML.Excel;
using Despensa.Application.Productos.Excel;
using Despensa.Domain.Productos;

namespace Despensa.Application.Tests.Productos;

public class ProductoExcelWriterTests
{
    [Fact]
    public void Generar_CreaCatalogoYHojasPorProveedorYEsReimportable()
    {
        var productos = new List<ProductoExportacionExcel>
        {
            new("Distribuidora A", "12", "Yerba Mate", "7790072000011", "Almacén", 1000m, 1500m,
                TipoVenta.Unidad, 5m, 2m, true),
            new("Distribuidora A", null, "Sin Costo", null, "Bebidas", null, 200m,
                TipoVenta.Peso, 1.5m, 0m, false),
            new("Distribuidora B", "B-1", "Galletitas", null, "Almacén", 300m, 450m,
                TipoVenta.Unidad, 0m, 3m, true),
            new(null, "M-1", "Manual", "123", "Almacén", 50m, 100m,
                TipoVenta.Unidad, 2m, 1m, true)
        };

        var archivo = new ProductoExcelWriter().Generar(productos, new DateOnly(2026, 12, 21));

        Assert.Equal("productos-2026-12-21.xlsx", archivo.NombreArchivo);
        Assert.NotEmpty(archivo.Contenido);

        using (var libro = new XLWorkbook(new MemoryStream(archivo.Contenido)))
        {
            Assert.Equal(
                ["Catálogo", "Distribuidora A", "Distribuidora B"],
                libro.Worksheets.Select(hoja => hoja.Name).ToArray());

            var catalogo = libro.Worksheet("Catálogo");
            Assert.Equal("Proveedor", catalogo.Cell(1, 1).GetString());
            Assert.Equal("N°", catalogo.Cell(1, 2).GetString());
            Assert.Equal("Producto", catalogo.Cell(1, 3).GetString());
            Assert.Equal("Costo", catalogo.Cell(1, 4).GetString());
            Assert.Equal("Ganancia %", catalogo.Cell(1, 5).GetString());
            Assert.Equal("Público", catalogo.Cell(1, 6).GetString());
            Assert.Equal(5, catalogo.LastRowUsed()!.RowNumber());
            Assert.Equal("Distribuidora A", catalogo.Cell(2, 1).GetString());
            Assert.Equal("12", catalogo.Cell(2, 2).GetString());
            Assert.Equal("Yerba Mate", catalogo.Cell(2, 3).GetString());
            Assert.Equal(1000d, catalogo.Cell(2, 4).GetDouble());
            Assert.Equal(50d, catalogo.Cell(2, 5).GetDouble());
            Assert.Equal(1500d, catalogo.Cell(2, 6).GetDouble());

            var sinCosto = libro.Worksheet("Distribuidora A");
            Assert.Equal("N°", sinCosto.Cell(1, 1).GetString());
            Assert.Equal("Producto", sinCosto.Cell(1, 2).GetString());
            Assert.Equal("Costo", sinCosto.Cell(1, 3).GetString());
            Assert.Equal("Ganancia %", sinCosto.Cell(1, 4).GetString());
            Assert.Equal("Público", sinCosto.Cell(1, 5).GetString());
            var filaSinCosto = sinCosto.RowsUsed().Single(fila => fila.Cell(2).GetString() == "Sin Costo");
            Assert.True(filaSinCosto.Cell(3).IsEmpty());
            Assert.True(filaSinCosto.Cell(4).IsEmpty());
            Assert.Equal("Inactivo", filaSinCosto.Cell(11).GetString());
        }

        var relectura = new ProductoExcelReader().Leer(new MemoryStream(archivo.Contenido));

        var filasYerba = relectura.Filas.Where(fila => fila.Nombre == "Yerba Mate").ToList();
        Assert.Equal(2, filasYerba.Count);
        Assert.All(filasYerba, fila =>
        {
            Assert.Equal("Distribuidora A", fila.Proveedor);
            Assert.Equal("12", fila.CodigoProveedor);
            Assert.Equal(1000m, fila.PrecioCosto);
            Assert.Equal(1500m, fila.PrecioPublico);
        });

        var filaManual = Assert.Single(relectura.Filas, fila => fila.Nombre == "Manual");
        Assert.Null(filaManual.Proveedor);
        Assert.Equal("M-1", filaManual.CodigoProveedor);
    }

    [Fact]
    public void Generar_ConProveedorLargo_ConservaElNombreOriginalEnUnaColumnaParaReimportar()
    {
        const string proveedorLargo = "Distribuidora con un nombre demasiado largo para una hoja Excel";
        var productos = new List<ProductoExportacionExcel>
        {
            new(proveedorLargo, "A-1", "Producto prueba", null, "Almacén", 100m, 150m,
                TipoVenta.Unidad, 0m, 3m, true)
        };

        var archivo = new ProductoExcelWriter().Generar(productos, new DateOnly(2026, 12, 21));

        using (var libro = new XLWorkbook(new MemoryStream(archivo.Contenido)))
        {
            var hoja = libro.Worksheets.Single(hoja => hoja.Name != "Catálogo");
            Assert.True(hoja.Name.Length <= 31);
            Assert.NotEqual(proveedorLargo, hoja.Name);
            Assert.Equal("Proveedor", hoja.Cell(1, 1).GetString());
            Assert.Equal(proveedorLargo, hoja.Cell(2, 1).GetString());
            Assert.Equal("N°", hoja.Cell(1, 2).GetString());
        }

        var lectura = new ProductoExcelReader().Leer(new MemoryStream(archivo.Contenido));

        Assert.Equal(2, lectura.Filas.Count);
        Assert.All(lectura.Filas, fila => Assert.Equal(proveedorLargo, fila.Proveedor));
    }
}
