using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Despensa.Domain.Compras;
using Despensa.Domain.Stock;
using Despensa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Despensa.Api.IntegrationTests;

[Collection(ProductosApiCollection.NombreColeccion)]
public sealed class ProveedoresComprasEndpointsTests
{
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    private readonly ProductosApiFixture _fixture;

    public ProveedoresComprasEndpointsTests(ProductosApiFixture fixture)
    {
        _fixture = fixture;
    }

    private HttpClient Cliente => _fixture.Client!;

    private static string CodigoUnico()
    {
        return $"C{Guid.NewGuid():N}"[..14].ToUpperInvariant();
    }

    private static string NombreProveedorUnico(string prefijo = "Proveedor")
    {
        return $"{prefijo} {Guid.NewGuid():N}";
    }

    private async Task<ProveedorDto> CrearProveedorAsync(
        string? nombre = null,
        string? rubro = "Almacén",
        string? contacto = "Laura Díaz",
        string? telefono = "351 555-0100")
    {
        var response = await Cliente.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest(nombre ?? NombreProveedorUnico(), rubro, contacto, telefono));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var proveedor = await response.Content.ReadFromJsonAsync<ProveedorDto>(JsonOpciones);
        Assert.NotNull(proveedor);
        return proveedor!;
    }

    private async Task<ProductoCompraDto> CrearProductoAsync(
        decimal precio = 1500m,
        decimal stockInicial = 10m,
        string tipoVenta = "Unidad")
    {
        var response = await Cliente.PostAsJsonAsync(
            "/api/productos",
            new CrearProductoCompraRequest(
                $"Producto compra {Guid.NewGuid():N}",
                CodigoUnico(),
                "Almacén",
                precio,
                tipoVenta,
                stockInicial,
                2m));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var producto = await response.Content.ReadFromJsonAsync<ProductoCompraDto>(JsonOpciones);
        Assert.NotNull(producto);
        return producto!;
    }

    private async Task<decimal> ObtenerStockAsync(Guid productoId)
    {
        var producto = await Cliente.GetFromJsonAsync<ProductoCompraDto>($"/api/productos/{productoId}", JsonOpciones);
        Assert.NotNull(producto);
        return producto!.Stock;
    }

    [DockerFact]
    public async Task Get_SinCookie_Devuelve401()
    {
        using var anonimo = _fixture.Factory!.CreateClient();

        var proveedores = await anonimo.GetAsync("/api/proveedores");
        var compras = await anonimo.GetAsync("/api/compras");

        Assert.Equal(HttpStatusCode.Unauthorized, proveedores.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, compras.StatusCode);
    }

    [DockerFact]
    public async Task Proveedores_CrearActualizarCambiarEstadoYValidarDuplicados()
    {
        var nombre = NombreProveedorUnico("Distribuidora");
        var proveedor = await CrearProveedorAsync($"  {nombre}  ", "  Almacén  ", "Laura Díaz", "351 555-0100");
        Assert.Equal(nombre, proveedor.Nombre);
        Assert.Equal("Almacén", proveedor.Rubro);
        Assert.Equal("Laura Díaz", proveedor.Contacto);
        Assert.Equal("351 555-0100", proveedor.Telefono);
        Assert.True(proveedor.Activo);

        var duplicado = await Cliente.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest(nombre, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, duplicado.StatusCode);
        var errorDuplicado = await duplicado.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("proveedor_nombre_duplicado", errorDuplicado!.Code);

        var nombreNuevo = NombreProveedorUnico("Distribuidora Sur");
        var actualizar = await Cliente.PutAsJsonAsync(
            $"/api/proveedores/{proveedor.Id}",
            new ActualizarProveedorRequest(nombreNuevo, "Bebidas", null, null));
        Assert.Equal(HttpStatusCode.OK, actualizar.StatusCode);
        var actualizado = await actualizar.Content.ReadFromJsonAsync<ProveedorDto>(JsonOpciones);
        Assert.Equal(nombreNuevo, actualizado!.Nombre);
        Assert.Equal("Bebidas", actualizado.Rubro);
        Assert.Null(actualizado.Contacto);
        Assert.Null(actualizado.Telefono);

        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/proveedores/{proveedor.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);
        var desactivado = await desactivar.Content.ReadFromJsonAsync<ProveedorDto>(JsonOpciones);
        Assert.False(desactivado!.Activo);

        var listado = await Cliente.GetFromJsonAsync<List<ProveedorDto>>("/api/proveedores", JsonOpciones);
        Assert.NotNull(listado);
        Assert.Contains(listado!, p => p.Id == proveedor.Id && p.Nombre == nombreNuevo && !p.Activo);

        var inexistente = await Cliente.GetAsync($"/api/proveedores/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);

        var invalido = await Cliente.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest("A", null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        var errorInvalido = await invalido.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("validation_error", errorInvalido!.Code);
    }

    [DockerFact]
    public async Task Compra_PendienteNoTocaStock_YAlRecibirIngresaStockUnaSolaVez()
    {
        var proveedor = await CrearProveedorAsync();
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 10m);

        var crear = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(
                proveedor.Id,
                "  Factura A 0001-00001234  ",
                [new CrearCompraLineaRequest(producto.Id, 5m, 100m)],
                false));
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var compra = await crear.Content.ReadFromJsonAsync<CompraDto>(JsonOpciones);
        Assert.NotNull(compra);
        Assert.NotEqual(Guid.Empty, compra!.Id);
        Assert.True(compra.Numero > 0);
        Assert.Equal($"C-{compra.Numero:D6}", compra.NumeroInterno);
        Assert.Equal(proveedor.Id, compra.ProveedorId);
        Assert.Equal(proveedor.Nombre, compra.ProveedorNombre);
        Assert.Equal("Factura A 0001-00001234", compra.Comprobante);
        Assert.Equal("Pendiente", compra.Estado);
        Assert.Equal(500m, compra.Total);
        Assert.Equal(5m, compra.CantidadItems);
        Assert.Null(compra.FechaRecepcionUtc);
        var linea = Assert.Single(compra.Lineas);
        Assert.Equal(producto.Id, linea.ProductoId);
        Assert.Equal(producto.Nombre, linea.NombreProducto);
        Assert.Equal("Unidad", linea.TipoVenta);
        Assert.Equal(100m, linea.PrecioUnitario);
        Assert.Equal(5m, linea.Cantidad);
        Assert.Equal(500m, linea.Subtotal);
        Assert.Equal($"/api/compras/{compra.Id}", crear.Headers.Location?.ToString());
        Assert.Equal(10m, await ObtenerStockAsync(producto.Id));

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
            Assert.False(await dbContext.MovimientosStock.AnyAsync(x => x.CompraId == compra.Id));
            Assert.Equal(EstadoCompra.Pendiente, (await dbContext.Compras.FindAsync(compra.Id))!.Estado);
        }

        var listado = await Cliente.GetFromJsonAsync<List<CompraDto>>("/api/compras", JsonOpciones);
        Assert.NotNull(listado);
        Assert.Contains(listado!, c => c.Id == compra.Id && c.Estado == "Pendiente");

        var recibir = await Cliente.PostAsync($"/api/compras/{compra.Id}/recibir", content: null);
        Assert.Equal(HttpStatusCode.OK, recibir.StatusCode);
        var recibida = await recibir.Content.ReadFromJsonAsync<CompraDto>(JsonOpciones);
        Assert.NotNull(recibida);
        Assert.Equal("Recibida", recibida!.Estado);
        Assert.NotNull(recibida.FechaRecepcionUtc);
        Assert.Equal(15m, await ObtenerStockAsync(producto.Id));

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
            var movimiento = await dbContext.MovimientosStock.SingleAsync(x => x.CompraId == compra.Id);
            Assert.Equal(producto.Id, movimiento.ProductoId);
            Assert.Equal(TipoMovimientoStock.Entrada, movimiento.Tipo);
            Assert.Equal(5m, movimiento.Cantidad);
            Assert.Equal("Recepción de compra", movimiento.Motivo);
            Assert.Null(movimiento.VentaId);
        }

        var segundaRecepcion = await Cliente.PostAsync($"/api/compras/{compra.Id}/recibir", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, segundaRecepcion.StatusCode);
        var error = await segundaRecepcion.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("compra_ya_recibida", error!.Code);
        Assert.Equal(15m, await ObtenerStockAsync(producto.Id));

        var detalle = await Cliente.GetFromJsonAsync<CompraDto>($"/api/compras/{compra.Id}", JsonOpciones);
        Assert.NotNull(detalle);
        Assert.Equal("Recibida", detalle!.Estado);

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
            Assert.Equal(1, await dbContext.MovimientosStock.CountAsync(x => x.CompraId == compra.Id));
        }
    }

    [DockerFact]
    public async Task Compra_RecibirAhoraIngresaStockYValidaProveedorActivoYLineas()
    {
        var proveedor = await CrearProveedorAsync();
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 10m);

        var crear = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(
                proveedor.Id,
                null,
                [new CrearCompraLineaRequest(producto.Id, 2m, 250m)],
                true));
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var compra = await crear.Content.ReadFromJsonAsync<CompraDto>(JsonOpciones);
        Assert.NotNull(compra);
        Assert.Equal("Recibida", compra!.Estado);
        Assert.NotNull(compra.FechaRecepcionUtc);
        Assert.Equal(500m, compra.Total);
        Assert.Equal(12m, await ObtenerStockAsync(producto.Id));

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
            var movimiento = await dbContext.MovimientosStock.SingleAsync(x => x.CompraId == compra.Id);
            Assert.Equal(TipoMovimientoStock.Entrada, movimiento.Tipo);
            Assert.Equal(2m, movimiento.Cantidad);
        }

        var inactivo = await CrearProveedorAsync();
        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/proveedores/{inactivo.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);

        var conInactivo = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(
                inactivo.Id,
                null,
                [new CrearCompraLineaRequest(producto.Id, 1m, 100m)],
                false));
        Assert.Equal(HttpStatusCode.BadRequest, conInactivo.StatusCode);
        var errorInactivo = await conInactivo.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("compra_proveedor_inactivo", errorInactivo!.Code);
        Assert.Equal(12m, await ObtenerStockAsync(producto.Id));

        var sinLineas = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(proveedor.Id, null, [], false));
        Assert.Equal(HttpStatusCode.BadRequest, sinLineas.StatusCode);
        var errorSinLineas = await sinLineas.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("validation_error", errorSinLineas!.Code);

        var repetida = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(
                proveedor.Id,
                null,
                [new CrearCompraLineaRequest(producto.Id, 1m, 100m), new CrearCompraLineaRequest(producto.Id, 2m, 100m)],
                false));
        Assert.Equal(HttpStatusCode.BadRequest, repetida.StatusCode);
        var errorRepetida = await repetida.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("validation_error", errorRepetida!.Code);

        var fraccionUnidad = await Cliente.PostAsJsonAsync(
            "/api/compras",
            new CrearCompraRequest(
                proveedor.Id,
                null,
                [new CrearCompraLineaRequest(producto.Id, 1.5m, 100m)],
                false));
        Assert.Equal(HttpStatusCode.BadRequest, fraccionUnidad.StatusCode);
        var errorFraccion = await fraccionUnidad.Content.ReadFromJsonAsync<ErrorProveedorDto>(JsonOpciones);
        Assert.Equal("compra_cantidad_invalida", errorFraccion!.Code);

        var inexistente = await Cliente.GetAsync($"/api/compras/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        var recibirInexistente = await Cliente.PostAsync($"/api/compras/{Guid.NewGuid()}/recibir", content: null);
        Assert.Equal(HttpStatusCode.NotFound, recibirInexistente.StatusCode);
    }

    private sealed record CrearProveedorRequest(
        string Nombre,
        string? Rubro,
        string? Contacto,
        string? Telefono);

    private sealed record ActualizarProveedorRequest(
        string Nombre,
        string? Rubro,
        string? Contacto,
        string? Telefono);

    private sealed record ProveedorDto(
        Guid Id,
        string Nombre,
        string? Rubro,
        string? Contacto,
        string? Telefono,
        bool Activo,
        DateTime FechaCreacionUtc,
        DateTime FechaActualizacionUtc);

    private sealed record CrearProductoCompraRequest(
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal StockInicial,
        decimal StockMinimo);

    private sealed record ProductoCompraDto(
        Guid Id,
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal Stock,
        decimal StockMinimo,
        bool Activo);

    private sealed record CrearCompraLineaRequest(Guid ProductoId, decimal Cantidad, decimal PrecioUnitario);

    private sealed record CrearCompraRequest(
        Guid ProveedorId,
        string? Comprobante,
        List<CrearCompraLineaRequest> Lineas,
        bool RecibirAhora);

    private sealed record CompraLineaDto(
        Guid ProductoId,
        string NombreProducto,
        string TipoVenta,
        decimal PrecioUnitario,
        decimal Cantidad,
        decimal Subtotal);

    private sealed record CompraDto(
        Guid Id,
        int Numero,
        string NumeroInterno,
        DateTime FechaUtc,
        Guid ProveedorId,
        string ProveedorNombre,
        string? Comprobante,
        string Estado,
        decimal Total,
        decimal CantidadItems,
        DateTime? FechaRecepcionUtc,
        List<CompraLineaDto> Lineas);

    private sealed record ErrorProveedorDto(string Code, string Message);
}
