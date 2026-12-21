using Despensa.Application.Common.Interfaces;
using Despensa.Application.Productos.Excel;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Proveedores;

namespace Despensa.Application.Productos.ImportarExcel;

public sealed record ImportarProductosExcelResultado(
    int FilasValidas,
    int ProductosCreados,
    int ProductosActualizados,
    int ProductosVinculados,
    int ProveedoresCreados,
    int FilasOmitidasSinPrecio,
    int FilasDuplicadas,
    int FilasConError,
    int HojasOmitidas,
    IReadOnlyList<string> HojasSinImportar,
    IReadOnlyList<ProductoExcelError> Errores);

public sealed class ImportarProductosExcelHandler
{
    private const string CategoriaPorDefecto = "Almac\u00e9n";
    private const decimal StockMinimoPorDefecto = 3m;

    private readonly IProductoRepository _productoRepository;
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductoExcelReader _excelReader;

    public ImportarProductosExcelHandler(
        IProductoRepository productoRepository,
        IProveedorRepository proveedorRepository,
        IUnitOfWork unitOfWork,
        IProductoExcelReader excelReader)
    {
        _productoRepository = productoRepository;
        _proveedorRepository = proveedorRepository;
        _unitOfWork = unitOfWork;
        _excelReader = excelReader;
    }

    public async Task<ImportarProductosExcelResultado> HandleAsync(
        Stream archivo,
        CancellationToken cancellationToken = default)
    {
        LecturaExcelProductos lectura;
        try
        {
            lectura = _excelReader.Leer(archivo);
        }
        catch (InvalidDataException ex)
        {
            throw new BusinessRuleException("producto_excel_invalido", ex.Message);
        }

        var proveedores = await _proveedorRepository.ListarAsync(cancellationToken);
        var proveedoresPorNombre = new Dictionary<string, Proveedor>(StringComparer.Ordinal);
        foreach (var proveedor in proveedores)
        {
            var clave = ProductoExcelNormalizacion.NormalizarNombre(proveedor.Nombre);
            if (clave.Length > 0 && !proveedoresPorNombre.ContainsKey(clave))
            {
                proveedoresPorNombre[clave] = proveedor;
            }
        }

        var productos = await _productoRepository.ListarTodosParaImportarAsync(cancellationToken);
        var productosPorProveedor = new Dictionary<(Guid ProveedorId, string Nombre), List<Producto>>();
        var productosSinProveedor = new Dictionary<string, List<Producto>>(StringComparer.Ordinal);

        foreach (var producto in productos)
        {
            var nombreNormalizado = ProductoExcelNormalizacion.NormalizarNombre(producto.Nombre);
            if (producto.ProveedorId.HasValue)
            {
                AgregarProductoMapa(productosPorProveedor, (producto.ProveedorId.Value, nombreNormalizado), producto);
            }
            else
            {
                AgregarProductoMapa(productosSinProveedor, nombreNormalizado, producto);
            }
        }

        // Si el archivo repite el mismo producto para el mismo proveedor, gana la última fila.
        var filasUnicas = new List<ProductoExcelFila>();
        var indicePorClave = new Dictionary<(string? Proveedor, string Nombre), int>();
        var duplicadas = 0;

        foreach (var fila in lectura.Filas)
        {
            var clave = (
                Proveedor: fila.Proveedor is null
                    ? null
                    : ProductoExcelNormalizacion.NormalizarNombre(fila.Proveedor),
                Nombre: ProductoExcelNormalizacion.NormalizarNombre(fila.Nombre));

            if (indicePorClave.TryGetValue(clave, out var indice))
            {
                filasUnicas[indice] = fila;
                duplicadas++;
            }
            else
            {
                indicePorClave[clave] = filasUnicas.Count;
                filasUnicas.Add(fila);
            }
        }

        var errores = new List<ProductoExcelError>(lectura.Errores);
        var creados = 0;
        var actualizados = 0;
        var vinculados = 0;
        var proveedoresCreados = 0;
        var filasConError = lectura.FilasOmitidasInvalidas;

        foreach (var fila in filasUnicas)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var nombreNormalizado = ProductoExcelNormalizacion.NormalizarNombre(fila.Nombre);

                Guid? proveedorId = null;
                Proveedor? proveedor = null;
                if (fila.Proveedor is not null)
                {
                    var proveedorClave = ProductoExcelNormalizacion.NormalizarNombre(fila.Proveedor);
                    if (!proveedoresPorNombre.TryGetValue(proveedorClave, out proveedor))
                    {
                        proveedor = Proveedor.Crear(fila.Proveedor);
                        await _proveedorRepository.AgregarAsync(proveedor, cancellationToken);
                        proveedoresPorNombre[proveedorClave] = proveedor;
                        proveedoresCreados++;
                    }

                    proveedorId = proveedor.Id;
                }

                Producto? existente = null;
                var esVinculacion = false;

                if (proveedorId.HasValue)
                {
                    if (productosPorProveedor.TryGetValue((proveedorId.Value, nombreNormalizado), out var encontrados))
                    {
                        if (encontrados.Count > 1)
                        {
                            filasConError++;
                            AgregarError(errores, fila,
                                "Hay más de un producto con ese nombre para el proveedor; no se actualizó.");
                            continue;
                        }

                        existente = encontrados[0];
                    }
                    else if (productosSinProveedor.TryGetValue(nombreNormalizado, out var legados))
                    {
                        // Solo se vincula un producto manual único. Si hay varios con el mismo
                        // nombre se dejan intactos y se crea el producto del proveedor.
                        if (legados.Count == 1)
                        {
                            existente = legados[0];
                            esVinculacion = true;
                        }
                    }
                }
                else if (productosSinProveedor.TryGetValue(nombreNormalizado, out var sinProveedor))
                {
                    if (sinProveedor.Count > 1)
                    {
                        filasConError++;
                        AgregarError(errores, fila,
                            "Hay más de un producto sin proveedor con ese nombre; no se actualizó.");
                        continue;
                    }

                    if (sinProveedor.Count == 1)
                    {
                        existente = sinProveedor[0];
                    }
                }

                if (existente is not null)
                {
                    var nuevoCosto = fila.PrecioCosto ?? existente.PrecioCosto;
                    var nuevoCodigoProveedor = fila.CodigoProveedor ?? existente.CodigoProveedor;

                    existente.Actualizar(
                        fila.Nombre,
                        existente.CodigoBarras,
                        existente.Categoria,
                        fila.PrecioPublico,
                        existente.TipoVenta,
                        existente.StockMinimo,
                        nuevoCosto,
                        proveedorId ?? existente.ProveedorId,
                        nuevoCodigoProveedor,
                        existente.UnidadesPorCaja,
                        existente.GananciaPorcentaje);

                    if (esVinculacion && proveedorId.HasValue)
                    {
                        QuitarProductoMapa(productosSinProveedor, nombreNormalizado, existente);
                        AgregarProductoMapa(productosPorProveedor, (proveedorId.Value, nombreNormalizado), existente);
                        vinculados++;
                    }

                    actualizados++;
                    continue;
                }

                var nuevo = Producto.Crear(
                    fila.Nombre,
                    null,
                    CategoriaPorDefecto,
                    fila.PrecioPublico,
                    TipoVenta.Unidad,
                    0m,
                    StockMinimoPorDefecto,
                    fila.PrecioCosto,
                    proveedorId,
                    fila.CodigoProveedor);

                await _productoRepository.AgregarAsync(nuevo, cancellationToken);

                if (proveedorId.HasValue)
                {
                    AgregarProductoMapa(productosPorProveedor, (proveedorId.Value, nombreNormalizado), nuevo);
                }
                else
                {
                    AgregarProductoMapa(productosSinProveedor, nombreNormalizado, nuevo);
                }

                creados++;
            }
            catch (BusinessRuleException ex)
            {
                filasConError++;
                AgregarError(errores, fila, ex.Message);
            }
        }

        if (creados > 0 || actualizados > 0 || proveedoresCreados > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new ImportarProductosExcelResultado(
            lectura.Filas.Count,
            creados,
            actualizados,
            vinculados,
            proveedoresCreados,
            lectura.FilasOmitidasSinPrecio,
            duplicadas,
            filasConError,
            lectura.HojasOmitidas.Count,
            lectura.HojasOmitidas,
            errores);
    }

    private static void AgregarProductoMapa<TClave>(
        Dictionary<TClave, List<Producto>> mapa,
        TClave clave,
        Producto producto)
        where TClave : notnull
    {
        if (!mapa.TryGetValue(clave, out var lista))
        {
            lista = [];
            mapa[clave] = lista;
        }

        lista.Add(producto);
    }

    private static void QuitarProductoMapa<TClave>(
        Dictionary<TClave, List<Producto>> mapa,
        TClave clave,
        Producto producto)
        where TClave : notnull
    {
        if (mapa.TryGetValue(clave, out var lista))
        {
            lista.Remove(producto);
            if (lista.Count == 0)
            {
                mapa.Remove(clave);
            }
        }
    }

    private static void AgregarError(List<ProductoExcelError> errores, ProductoExcelFila fila, string mensaje)
    {
        if (errores.Count < 200)
        {
            errores.Add(new ProductoExcelError(fila.Hoja, fila.Fila, mensaje));
        }
    }
}
