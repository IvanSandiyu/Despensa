using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Despensa.Domain.Caja;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using Despensa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Despensa.Api.IntegrationTests;

[Collection(ProductosApiCollection.NombreColeccion)]
public sealed class VentasEndpointsTests
{
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    private readonly ProductosApiFixture _fixture;

    public VentasEndpointsTests(ProductosApiFixture fixture)
    {
        _fixture = fixture;
    }

    private HttpClient Cliente => _fixture.Client!;

    private static string CodigoUnico()
    {
        return $"V{Guid.NewGuid():N}"[..14].ToUpperInvariant();
    }

    private async Task<ProductoVentaDto> CrearProductoAsync(
        string? nombre = null,
        decimal precio = 1500m,
        string tipoVenta = "Unidad",
        decimal stockInicial = 10m,
        decimal stockMinimo = 2m)
    {
        var request = new CrearProductoRequest(
            nombre ?? $"Producto de venta {Guid.NewGuid():N}",
            CodigoUnico(),
            "Almacén",
            precio,
            tipoVenta,
            stockInicial,
            stockMinimo);

        var response = await Cliente.PostAsJsonAsync("/api/productos", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var producto = await response.Content.ReadFromJsonAsync<ProductoVentaDto>(JsonOpciones);
        Assert.NotNull(producto);
        return producto!;
    }

    private async Task<decimal> ObtenerStockAsync(Guid productoId)
    {
        var producto = await Cliente.GetFromJsonAsync<ProductoVentaDto>($"/api/productos/{productoId}", JsonOpciones);
        Assert.NotNull(producto);
        return producto!.Stock;
    }

    private async Task<VentaDto> CrearVentaAsync(
        string? cliente,
        string medioPago,
        params (Guid ProductoId, decimal Cantidad)[] lineas)
    {
        var request = new CrearVentaRequest(
            cliente,
            medioPago,
            lineas.Select(linea => new CrearVentaLineaRequest(linea.ProductoId, linea.Cantidad)).ToList(),
            null);

        var response = await Cliente.PostAsJsonAsync("/api/ventas", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var venta = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOpciones);
        Assert.NotNull(venta);
        return venta!;
    }

    [DockerFact]
    public async Task Get_SinCookie_Devuelve401()
    {
        using var anonimo = _fixture.Factory!.CreateClient();

        var response = await anonimo.GetAsync("/api/ventas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [DockerFact]
    public async Task Post_CreaVentaCompleta_DescuentaStockYRegistraCajaYMovimientoStock()
    {
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 10m);
        var request = new CrearVentaRequest(
            null,
            "Efectivo",
            [new CrearVentaLineaRequest(producto.Id, 3m)]);

        var response = await Cliente.PostAsJsonAsync("/api/ventas", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var venta = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOpciones);
        Assert.NotNull(venta);
        Assert.NotEqual(Guid.Empty, venta!.Id);
        Assert.True(venta.Numero > 0);
        Assert.Equal($"V-{venta.Numero:D6}", venta.NumeroComprobante);
        Assert.Equal("Consumidor final", venta.Cliente);
        Assert.Equal("Efectivo", venta.MedioPago);
        Assert.Equal("Cobrada", venta.Estado);
        Assert.Equal(4500m, venta.Total);
        Assert.Equal(3m, venta.CantidadItems);
        Assert.Null(venta.FechaAnulacionUtc);
        Assert.Equal($"/api/ventas/{venta.Id}", response.Headers.Location?.ToString());

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(producto.Id, linea.ProductoId);
        Assert.Equal(producto.Nombre, linea.NombreProducto);
        Assert.Equal("Unidad", linea.TipoVenta);
        Assert.Equal(1500m, linea.PrecioUnitario);
        Assert.Equal(3m, linea.Cantidad);
        Assert.Equal(4500m, linea.Subtotal);

        Assert.Equal(7m, await ObtenerStockAsync(producto.Id));

        using var scope = _fixture.Factory!.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();

        var ventaPersistida = await dbContext.Ventas
            .Include(x => x.Lineas)
            .SingleOrDefaultAsync(x => x.Id == venta.Id);
        Assert.NotNull(ventaPersistida);
        Assert.Equal(EstadoVenta.Cobrada, ventaPersistida!.Estado);
        Assert.Single(ventaPersistida.Lineas);

        var movimientosStock = await dbContext.MovimientosStock
            .Where(x => x.VentaId == venta.Id)
            .ToListAsync();
        var movimientoStock = Assert.Single(movimientosStock);
        Assert.Equal(producto.Id, movimientoStock.ProductoId);
        Assert.Equal(TipoMovimientoStock.Salida, movimientoStock.Tipo);
        Assert.Equal(3m, movimientoStock.Cantidad);
        Assert.Equal("Venta", movimientoStock.Motivo);

        var movimientosCaja = await dbContext.MovimientosCaja
            .Where(x => x.VentaId == venta.Id)
            .ToListAsync();
        var movimientoCaja = Assert.Single(movimientosCaja);
        Assert.Equal(TipoMovimientoCaja.Ingreso, movimientoCaja.Tipo);
        Assert.Equal(MedioPago.Efectivo, movimientoCaja.MedioPago);
        Assert.Equal(4500m, movimientoCaja.Monto);
        Assert.Equal("Venta", movimientoCaja.Concepto);

        var listado = await Cliente.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOpciones);
        Assert.NotNull(listado);
        Assert.Contains(listado!, v => v.Id == venta.Id && v.NumeroComprobante == venta.NumeroComprobante);
    }

    [DockerFact]
    public async Task Post_GuardaElPrecioDelMomentoAunqueLuegoCambieElProducto()
    {
        var producto = await CrearProductoAsync(precio: 1000m, stockInicial: 10m);
        var primera = await CrearVentaAsync(null, "Efectivo", (producto.Id, 2m));
        Assert.Equal(2000m, primera.Total);
        Assert.Equal(1000m, Assert.Single(primera.Lineas).PrecioUnitario);

        var actualizar = new ActualizarProductoRequest(
            producto.Nombre,
            producto.CodigoBarras,
            producto.Categoria,
            2500m,
            producto.TipoVenta,
            producto.StockMinimo);
        var update = await Cliente.PutAsJsonAsync($"/api/productos/{producto.Id}", actualizar);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var releida = await Cliente.GetFromJsonAsync<VentaDto>($"/api/ventas/{primera.Id}", JsonOpciones);
        Assert.NotNull(releida);
        Assert.Equal(2000m, releida!.Total);
        var lineaReleida = Assert.Single(releida.Lineas);
        Assert.Equal(1000m, lineaReleida.PrecioUnitario);
        Assert.Equal(2000m, lineaReleida.Subtotal);

        var segunda = await CrearVentaAsync(null, "Tarjeta", (producto.Id, 1m));
        Assert.Equal(2500m, segunda.Total);
        Assert.Equal(2500m, Assert.Single(segunda.Lineas).PrecioUnitario);
    }

    [DockerFact]
    public async Task Post_SinStockSuficiente_Devuelve400YNoModificaStockNiCreaMovimientos()
    {
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 2m);

        var response = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Efectivo", [new CrearVentaLineaRequest(producto.Id, 3m)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.NotNull(error);
        Assert.Equal("venta_stock_insuficiente", error!.Code);
        Assert.Contains(producto.Nombre, error.Message);
        Assert.Equal(2m, await ObtenerStockAsync(producto.Id));

        using var scope = _fixture.Factory!.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
        Assert.False(await dbContext.MovimientosStock.AnyAsync(x => x.ProductoId == producto.Id));
        Assert.False(await dbContext.Ventas.AnyAsync(x => x.Lineas.Any(l => l.ProductoId == producto.Id)));
    }

    [DockerFact]
    public async Task Post_ProductoInactivo_Devuelve400YNoDescuentaStock()
    {
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 5m);
        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/productos/{producto.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);

        var response = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Efectivo", [new CrearVentaLineaRequest(producto.Id, 1m)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("venta_producto_inactivo", error!.Code);
        Assert.Equal(5m, await ObtenerStockAsync(producto.Id));
    }

    [DockerFact]
    public async Task Post_VentaFiada_RequiereClienteRegistradoYActualizaDeudaYMovimientos()
    {
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 5m);

        var sinCliente = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest("María González", "Fiado", [new CrearVentaLineaRequest(producto.Id, 1m)], null));
        Assert.Equal(HttpStatusCode.BadRequest, sinCliente.StatusCode);
        var error = await sinCliente.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("venta_cliente_fiado_requerido", error!.Code);
        Assert.Equal(5m, await ObtenerStockAsync(producto.Id));

        var nombreCliente = $"Cliente fiado {Guid.NewGuid():N}";
        var crearCliente = await Cliente.PostAsJsonAsync(
            "/api/fiado/clientes",
            new CrearClienteFiadoRequest(nombreCliente, "351 555-0100"));
        Assert.Equal(HttpStatusCode.Created, crearCliente.StatusCode);
        var clienteFiado = await crearCliente.Content.ReadFromJsonAsync<ClienteFiadoDto>(JsonOpciones);
        Assert.NotNull(clienteFiado);

        var response = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(
                null,
                "Fiado",
                [new CrearVentaLineaRequest(producto.Id, 2m)],
                clienteFiado!.Id));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var venta = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOpciones);
        Assert.NotNull(venta);
        Assert.Equal(nombreCliente, venta!.Cliente);
        Assert.Equal(clienteFiado.Id, venta.ClienteFiadoId);
        Assert.Equal("Fiado", venta.MedioPago);
        Assert.Equal(3000m, venta.Total);
        Assert.Equal(3m, await ObtenerStockAsync(producto.Id));

        var clienteActualizado = await Cliente.GetFromJsonAsync<ClienteFiadoDto>(
            $"/api/fiado/clientes/{clienteFiado.Id}",
            JsonOpciones);
        Assert.NotNull(clienteActualizado);
        Assert.Equal(3000m, clienteActualizado!.Deuda);

        using var scope = _fixture.Factory!.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
        var movimientoCaja = await dbContext.MovimientosCaja.SingleAsync(x => x.VentaId == venta.Id);
        Assert.Equal(MedioPago.Fiado, movimientoCaja.MedioPago);
        Assert.Equal(TipoMovimientoCaja.Ingreso, movimientoCaja.Tipo);
        Assert.Equal(3000m, movimientoCaja.Monto);

        var movimientoFiado = await dbContext.MovimientosFiado.SingleAsync(x => x.VentaId == venta.Id);
        Assert.Equal(clienteFiado.Id, movimientoFiado.ClienteFiadoId);
        Assert.Equal(Despensa.Domain.Fiado.TipoMovimientoFiado.VentaFiada, movimientoFiado.Tipo);
        Assert.Equal(3000m, movimientoFiado.Monto);
    }

    [DockerFact]
    public async Task Anular_VentaFiada_RevierteDeudaYRegistraMovimientoDeAnulacion()
    {
        var producto = await CrearProductoAsync(precio: 1000m, stockInicial: 5m);
        var crearCliente = await Cliente.PostAsJsonAsync(
            "/api/fiado/clientes",
            new CrearClienteFiadoRequest($"Cliente anulación {Guid.NewGuid():N}", null));
        var clienteFiado = await crearCliente.Content.ReadFromJsonAsync<ClienteFiadoDto>(JsonOpciones);
        Assert.NotNull(clienteFiado);

        var crearVenta = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Fiado", [new CrearVentaLineaRequest(producto.Id, 2m)], clienteFiado!.Id));
        Assert.Equal(HttpStatusCode.Created, crearVenta.StatusCode);
        var venta = await crearVenta.Content.ReadFromJsonAsync<VentaDto>(JsonOpciones);
        Assert.NotNull(venta);

        var anular = await Cliente.PostAsync($"/api/ventas/{venta!.Id}/anular", content: null);
        Assert.Equal(HttpStatusCode.OK, anular.StatusCode);
        Assert.Equal(5m, await ObtenerStockAsync(producto.Id));

        var clienteActualizado = await Cliente.GetFromJsonAsync<ClienteFiadoDto>(
            $"/api/fiado/clientes/{clienteFiado.Id}",
            JsonOpciones);
        Assert.NotNull(clienteActualizado);
        Assert.Equal(0m, clienteActualizado!.Deuda);

        using var scope = _fixture.Factory!.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
        var movimientosFiado = await dbContext.MovimientosFiado
            .Where(x => x.VentaId == venta.Id)
            .OrderBy(x => x.FechaUtc)
            .ToListAsync();
        Assert.Equal(2, movimientosFiado.Count);
        Assert.Contains(movimientosFiado, m => m.Tipo == Despensa.Domain.Fiado.TipoMovimientoFiado.VentaFiada);
        Assert.Contains(movimientosFiado, m => m.Tipo == Despensa.Domain.Fiado.TipoMovimientoFiado.AnulacionVenta);
    }

    [DockerFact]
    public async Task Post_DatosInvalidos_Devuelve400ValidationError()
    {
        var sinLineas = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Efectivo", []));
        Assert.Equal(HttpStatusCode.BadRequest, sinLineas.StatusCode);
        var errorSinLineas = await sinLineas.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("validation_error", errorSinLineas!.Code);

        var producto = await CrearProductoAsync(stockInicial: 5m);
        var cantidadNegativa = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Efectivo", [new CrearVentaLineaRequest(producto.Id, -2m)]));
        Assert.Equal(HttpStatusCode.BadRequest, cantidadNegativa.StatusCode);
        var errorCantidad = await cantidadNegativa.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("validation_error", errorCantidad!.Code);

        var productoInexistente = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaRequest(null, "Efectivo", [new CrearVentaLineaRequest(Guid.NewGuid(), 1m)]));
        Assert.Equal(HttpStatusCode.BadRequest, productoInexistente.StatusCode);
        var errorProducto = await productoInexistente.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("venta_producto_no_encontrado", errorProducto!.Code);
    }

    [DockerFact]
    public async Task Anular_ConservaLaVentaReponeStockYRegistraEgresoYSoloSePuedeUnaVez()
    {
        var producto = await CrearProductoAsync(precio: 1500m, stockInicial: 10m);
        var venta = await CrearVentaAsync(null, "Efectivo", (producto.Id, 4m));
        Assert.Equal(6m, await ObtenerStockAsync(producto.Id));

        var response = await Cliente.PostAsync($"/api/ventas/{venta.Id}/anular", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var anulada = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOpciones);
        Assert.NotNull(anulada);
        Assert.Equal(venta.Id, anulada!.Id);
        Assert.Equal(venta.Numero, anulada.Numero);
        Assert.Equal("Anulada", anulada.Estado);
        Assert.NotNull(anulada.FechaAnulacionUtc);
        Assert.Equal(6000m, anulada.Total);
        Assert.Single(anulada.Lineas);
        Assert.Equal(10m, await ObtenerStockAsync(producto.Id));

        var releida = await Cliente.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}", JsonOpciones);
        Assert.NotNull(releida);
        Assert.Equal("Anulada", releida!.Estado);
        var listado = await Cliente.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOpciones);
        Assert.Contains(listado!, v => v.Id == venta.Id && v.Estado == "Anulada");

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();

            var movimientosStock = await dbContext.MovimientosStock
                .Where(x => x.VentaId == venta.Id)
                .OrderBy(x => x.FechaUtc)
                .ToListAsync();
            Assert.Equal(2, movimientosStock.Count);
            Assert.Contains(movimientosStock, m => m.Tipo == TipoMovimientoStock.Salida && m.Cantidad == 4m);
            Assert.Contains(movimientosStock, m => m.Tipo == TipoMovimientoStock.Entrada && m.Cantidad == 4m);

            var movimientosCaja = await dbContext.MovimientosCaja
                .Where(x => x.VentaId == venta.Id)
                .ToListAsync();
            Assert.Equal(2, movimientosCaja.Count);
            Assert.Contains(movimientosCaja, m => m.Tipo == TipoMovimientoCaja.Ingreso && m.Monto == 6000m);
            Assert.Contains(movimientosCaja, m => m.Tipo == TipoMovimientoCaja.Egreso && m.Monto == 6000m);
        }

        var segundaAnulacion = await Cliente.PostAsync($"/api/ventas/{venta.Id}/anular", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, segundaAnulacion.StatusCode);
        var error = await segundaAnulacion.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("venta_ya_anulada", error!.Code);
        Assert.Equal(10m, await ObtenerStockAsync(producto.Id));

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
            Assert.Equal(2, await dbContext.MovimientosStock.CountAsync(x => x.VentaId == venta.Id));
            Assert.Equal(2, await dbContext.MovimientosCaja.CountAsync(x => x.VentaId == venta.Id));
        }
    }

    [DockerFact]
    public async Task GetYAnularVentaInexistente_Devuelven404()
    {
        var id = Guid.NewGuid();

        var get = await Cliente.GetAsync($"/api/ventas/{id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        var errorGet = await get.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("not_found", errorGet!.Code);

        var anular = await Cliente.PostAsync($"/api/ventas/{id}/anular", content: null);
        Assert.Equal(HttpStatusCode.NotFound, anular.StatusCode);
    }

    public sealed record CrearProductoRequest(
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal StockInicial,
        decimal StockMinimo);

    public sealed record ActualizarProductoRequest(
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal StockMinimo);

    public sealed record ProductoVentaDto(
        Guid Id,
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal Stock,
        decimal StockMinimo,
        bool Activo);

    public sealed record CrearVentaRequest(
        string? Cliente,
        string MedioPago,
        List<CrearVentaLineaRequest> Lineas,
        Guid? ClienteFiadoId = null);

    public sealed record CrearClienteFiadoRequest(
        string Nombre,
        string? Telefono);

    public sealed record ClienteFiadoDto(
        Guid Id,
        string Nombre,
        string? Telefono,
        decimal Deuda,
        bool Activo,
        DateTime FechaCreacionUtc,
        DateTime FechaActualizacionUtc);

    public sealed record CrearVentaLineaRequest(Guid ProductoId, decimal Cantidad);

    public sealed record VentaLineaDto(
        Guid ProductoId,
        string NombreProducto,
        string TipoVenta,
        decimal PrecioUnitario,
        decimal Cantidad,
        decimal Subtotal);

    public sealed record VentaDto(
        Guid Id,
        int Numero,
        string NumeroComprobante,
        DateTime FechaUtc,
        string Cliente,
        Guid? ClienteFiadoId,
        string MedioPago,
        string Estado,
        decimal Total,
        decimal CantidadItems,
        DateTime? FechaAnulacionUtc,
        List<VentaLineaDto> Lineas);

    public sealed record ErrorDto(string Code, string Message);
}
