using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.Excel;
using Despensa.Application.Productos.ImportarExcel;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Proveedores;

namespace Despensa.Application.Tests.Productos;

public class ImportarProductosExcelHandlerTests
{
    [Fact]
    public async Task Handle_CreaProveedorYProductoYActualizaExistenteConservandoDatosDelCatalogo()
    {
        var proveedorRepositorio = new ProveedorRepositorioFalso();
        var productoRepositorio = new ProductoRepositorioFalso();
        var unitOfWork = new UnitOfWorkFalso();

        var proveedorExistente = Proveedor.Crear("Distribuidora A");
        proveedorRepositorio.Proveedores.Add(proveedorExistente);

        var productoExistente = Producto.Crear(
            "Yerba Mate",
            "7790072000011",
            "Bebidas",
            1500m,
            TipoVenta.Peso,
            7m,
            2m,
            900m,
            proveedorExistente.Id,
            "VIEJO-1");
        productoRepositorio.Productos.Add(productoExistente);

        var lector = new LectorExcelFalso(new LecturaExcelProductos(
            [
                new ProductoExcelFila("Distribuidora A", "Distribuidora A", 2, "A-1", "Yerba Mate", 1200.50m, 1800m),
                new ProductoExcelFila("Nuevo Proveedor", "Nuevo Proveedor", 3, "N-9", "Galletitas Nuevas", 100m, 150m)
            ],
            4,
            1,
            ["Hoja vacía"],
            [new ProductoExcelError("Hoja vacía", 5, "Error de prueba")]));

        var handler = new ImportarProductosExcelHandler(
            productoRepositorio,
            proveedorRepositorio,
            unitOfWork,
            lector);

        var resultado = await handler.HandleAsync(Stream.Null);

        Assert.Equal(2, resultado.FilasValidas);
        Assert.Equal(1, resultado.ProductosCreados);
        Assert.Equal(1, resultado.ProductosActualizados);
        Assert.Equal(0, resultado.ProductosVinculados);
        Assert.Equal(1, resultado.ProveedoresCreados);
        Assert.Equal(4, resultado.FilasOmitidasSinPrecio);
        Assert.Equal(0, resultado.FilasDuplicadas);
        Assert.Equal(1, resultado.FilasConError);
        Assert.Equal(1, resultado.HojasOmitidas);
        Assert.Equal(["Hoja vacía"], resultado.HojasSinImportar);
        var error = Assert.Single(resultado.Errores);
        Assert.Equal("Error de prueba", error.Mensaje);
        Assert.Equal(1, unitOfWork.LlamadasGuardar);

        Assert.Equal(1800m, productoExistente.PrecioVenta);
        Assert.Equal(1200.50m, productoExistente.PrecioCosto);
        Assert.Equal("A-1", productoExistente.CodigoProveedor);
        Assert.Equal("Bebidas", productoExistente.Categoria);
        Assert.Equal(TipoVenta.Peso, productoExistente.TipoVenta);
        Assert.Equal(7m, productoExistente.StockActual);
        Assert.Equal(2m, productoExistente.StockMinimo);
        Assert.Equal(proveedorExistente.Id, productoExistente.ProveedorId);
        Assert.Equal("7790072000011", productoExistente.CodigoBarras);

        var proveedorNuevo = Assert.Single(
            proveedorRepositorio.Proveedores,
            proveedor => proveedor.Nombre == "Nuevo Proveedor");
        var productoCreado = Assert.Single(
            productoRepositorio.Productos,
            producto => producto.Nombre == "Galletitas Nuevas");

        Assert.Equal(proveedorNuevo.Id, productoCreado.ProveedorId);
        Assert.Equal("N-9", productoCreado.CodigoProveedor);
        Assert.Equal("Almacén", productoCreado.Categoria);
        Assert.Equal(TipoVenta.Unidad, productoCreado.TipoVenta);
        Assert.Equal(0m, productoCreado.StockActual);
        Assert.Equal(3m, productoCreado.StockMinimo);
        Assert.Equal(100m, productoCreado.PrecioCosto);
        Assert.Equal(150m, productoCreado.PrecioVenta);
        Assert.True(productoCreado.Activo);
    }

    [Fact]
    public async Task Handle_VinculaManualUnicoYNoTocaManualesDuplicados()
    {
        var proveedorRepositorio = new ProveedorRepositorioFalso();
        var productoRepositorio = new ProductoRepositorioFalso();
        var unitOfWork = new UnitOfWorkFalso();

        var proveedor = Proveedor.Crear("Proveedor X");
        proveedorRepositorio.Proveedores.Add(proveedor);

        var manualUnico = Producto.Crear("Producto Unico", null, "Almacén", 50m, TipoVenta.Unidad, 4m, 1m);
        var manualDuplicado1 = Producto.Crear("Producto Duplicado", null, "Almacén", 10m, TipoVenta.Unidad, 0m, 3m);
        var manualDuplicado2 = Producto.Crear("producto duplicado", null, "Almacén", 15m, TipoVenta.Unidad, 0m, 3m);
        productoRepositorio.Productos.AddRange([manualUnico, manualDuplicado1, manualDuplicado2]);

        var lector = new LectorExcelFalso(new LecturaExcelProductos(
            [
                new ProductoExcelFila("Proveedor X", "Proveedor X", 2, "C1", "Producto Unico", 25m, 80m),
                new ProductoExcelFila("Proveedor X", "Proveedor X", 3, "C2", "Producto Duplicado", 7m, 20m)
            ],
            0,
            0,
            [],
            []));

        var handler = new ImportarProductosExcelHandler(
            productoRepositorio,
            proveedorRepositorio,
            unitOfWork,
            lector);

        var resultado = await handler.HandleAsync(Stream.Null);

        Assert.Equal(1, resultado.ProductosVinculados);
        Assert.Equal(1, resultado.ProductosActualizados);
        Assert.Equal(1, resultado.ProductosCreados);
        Assert.Equal(0, resultado.FilasConError);
        Assert.Equal(1, unitOfWork.LlamadasGuardar);

        Assert.Equal(proveedor.Id, manualUnico.ProveedorId);
        Assert.Equal("C1", manualUnico.CodigoProveedor);
        Assert.Equal(25m, manualUnico.PrecioCosto);
        Assert.Equal(80m, manualUnico.PrecioVenta);
        Assert.Equal(4m, manualUnico.StockActual);

        Assert.Null(manualDuplicado1.ProveedorId);
        Assert.Equal(10m, manualDuplicado1.PrecioVenta);
        Assert.Null(manualDuplicado1.CodigoProveedor);
        Assert.Null(manualDuplicado2.ProveedorId);
        Assert.Equal(15m, manualDuplicado2.PrecioVenta);

        var productoCreado = Assert.Single(
            productoRepositorio.Productos,
            producto => producto.Id != manualUnico.Id &&
                        producto.Id != manualDuplicado1.Id &&
                        producto.Id != manualDuplicado2.Id);
        Assert.Equal(proveedor.Id, productoCreado.ProveedorId);
        Assert.Equal("Producto Duplicado", productoCreado.Nombre);
        Assert.Equal("C2", productoCreado.CodigoProveedor);
        Assert.Equal(7m, productoCreado.PrecioCosto);
        Assert.Equal(20m, productoCreado.PrecioVenta);
    }

    [Fact]
    public async Task Handle_DeduplicaPorProveedorYNombreYConservaLaUltimaFila()
    {
        var proveedorRepositorio = new ProveedorRepositorioFalso();
        var productoRepositorio = new ProductoRepositorioFalso();
        var unitOfWork = new UnitOfWorkFalso();

        var lector = new LectorExcelFalso(new LecturaExcelProductos(
            [
                new ProductoExcelFila("Proveedor X", "Hoja", 2, "V1", "Producto Repetido", 50m, 100m),
                new ProductoExcelFila("Proveedor X", "Hoja", 3, "V2", "producto repetido", 60m, 120m)
            ],
            0,
            0,
            [],
            []));

        var handler = new ImportarProductosExcelHandler(
            productoRepositorio,
            proveedorRepositorio,
            unitOfWork,
            lector);

        var resultado = await handler.HandleAsync(Stream.Null);

        Assert.Equal(2, resultado.FilasValidas);
        Assert.Equal(1, resultado.ProductosCreados);
        Assert.Equal(0, resultado.ProductosActualizados);
        Assert.Equal(1, resultado.FilasDuplicadas);
        Assert.Equal(1, resultado.ProveedoresCreados);
        Assert.Equal(1, unitOfWork.LlamadasGuardar);

        var producto = Assert.Single(productoRepositorio.Productos);
        Assert.Equal("producto repetido", producto.Nombre);
        Assert.Equal("V2", producto.CodigoProveedor);
        Assert.Equal(60m, producto.PrecioCosto);
        Assert.Equal(120m, producto.PrecioVenta);
    }

    [Fact]
    public async Task Handle_ArchivoInvalido_LanzaBusinessRuleException()
    {
        var handler = new ImportarProductosExcelHandler(
            new ProductoRepositorioFalso(),
            new ProveedorRepositorioFalso(),
            new UnitOfWorkFalso(),
            new LectorExcelFalso(new InvalidDataException("El archivo no es un Excel válido.")));

        var excepcion = await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.HandleAsync(Stream.Null));

        Assert.Equal("producto_excel_invalido", excepcion.Code);
        Assert.Contains("Excel", excepcion.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class LectorExcelFalso : IProductoExcelReader
    {
        private readonly LecturaExcelProductos? _lectura;
        private readonly Exception? _excepcion;

        public LectorExcelFalso(LecturaExcelProductos lectura)
        {
            _lectura = lectura;
        }

        public LectorExcelFalso(Exception excepcion)
        {
            _excepcion = excepcion;
        }

        public LecturaExcelProductos Leer(Stream archivo)
        {
            if (_excepcion is not null)
            {
                throw _excepcion;
            }

            return _lectura!;
        }
    }

    private sealed class ProveedorRepositorioFalso : IProveedorRepository
    {
        public List<Proveedor> Proveedores { get; } = [];

        public Task<IReadOnlyList<Proveedor>> ListarAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Proveedor>>(Proveedores.ToList());
        }

        public Task<IReadOnlyList<Proveedor>> ListarPaginadoAsync(
            int pagina,
            int tamanoPagina,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Proveedor>>(
                Proveedores.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToList());
        }

        public Task<int> ContarAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Proveedores.Count);
        }

        public Task<IReadOnlyList<Proveedor>> ObtenerPorIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            var solicitados = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Proveedor>>(
                Proveedores.Where(proveedor => solicitados.Contains(proveedor.Id)).ToList());
        }

        public Task<Proveedor?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Proveedores.FirstOrDefault(proveedor => proveedor.Id == id));
        }

        public Task<bool> ExisteNombreAsync(
            string nombre,
            Guid? excluirId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Proveedores.Any(proveedor =>
                proveedor.Id != excluirId &&
                string.Equals(proveedor.Nombre, nombre.Trim(), StringComparison.OrdinalIgnoreCase)));
        }

        public Task AgregarAsync(Proveedor proveedor, CancellationToken cancellationToken = default)
        {
            Proveedores.Add(proveedor);
            return Task.CompletedTask;
        }
    }

    private sealed class ProductoRepositorioFalso : IProductoRepository
    {
        public List<Producto> Productos { get; } = [];

        public Task<IReadOnlyList<Producto>> ListarAsync(
            string? busqueda,
            string? categoria,
            bool soloBajoStock,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Producto>>(Productos.ToList());
        }

        public Task<IReadOnlyList<Producto>> ListarPaginadoAsync(
            string? busqueda,
            string? categoria,
            bool soloBajoStock,
            int pagina,
            int tamanoPagina,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Producto>>(
                Productos.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToList());
        }

        public Task<int> ContarAsync(
            string? busqueda,
            string? categoria,
            bool soloBajoStock,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Productos.Count);
        }

        public Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Productos.FirstOrDefault(producto => producto.Id == id));
        }

        public Task<IReadOnlyList<Producto>> ObtenerPorIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            var solicitados = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Producto>>(
                Productos.Where(producto => solicitados.Contains(producto.Id)).ToList());
        }

        public Task<bool> ExisteCodigoBarrasAsync(
            string codigoBarras,
            Guid? excluirId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Productos.Any(producto =>
                producto.Id != excluirId && producto.CodigoBarras == codigoBarras));
        }

        public Task<IReadOnlyList<Producto>> ListarTodosParaImportarAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Producto>>(Productos.ToList());
        }

        public Task AgregarAsync(Producto producto, CancellationToken cancellationToken = default)
        {
            Productos.Add(producto);
            return Task.CompletedTask;
        }
    }

    private sealed class UnitOfWorkFalso : IUnitOfWork
    {
        public int LlamadasGuardar { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            LlamadasGuardar++;
            return Task.FromResult(1);
        }
    }
}
