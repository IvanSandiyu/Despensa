using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Despensa.Domain.Caja;
using Despensa.Domain.Fiado;
using Despensa.Domain.Ventas;
using Despensa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Despensa.Api.IntegrationTests;

[Collection(ProductosApiCollection.NombreColeccion)]
public sealed class FiadoEndpointsTests
{
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    private readonly ProductosApiFixture _fixture;

    public FiadoEndpointsTests(ProductosApiFixture fixture)
    {
        _fixture = fixture;
    }

    private HttpClient Cliente => _fixture.Client!;

    private static string CodigoUnico()
    {
        return $"F{Guid.NewGuid():N}"[..14].ToUpperInvariant();
    }

    private static string NombreClienteUnico(string prefijo = "Cliente fiado")
    {
        return $"{prefijo} {Guid.NewGuid():N}";
    }

    private async Task<ClienteFiadoDto> CrearClienteAsync(
        string? nombre = null,
        string? telefono = "351 555-0100")
    {
        var response = await Cliente.PostAsJsonAsync(
            "/api/fiado/clientes",
            new CrearClienteFiadoRequest(nombre ?? NombreClienteUnico(), telefono));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var cliente = await response.Content.ReadFromJsonAsync<ClienteFiadoDto>(JsonOpciones);
        Assert.NotNull(cliente);
        return cliente!;
    }

    private async Task<ProductoFiadoDto> CrearProductoAsync(
        decimal precio = 1000m,
        decimal stockInicial = 10m)
    {
        var request = new CrearProductoFiadoRequest(
            $"Producto fiado {Guid.NewGuid():N}",
            CodigoUnico(),
            "Almacén",
            precio,
            "Unidad",
            stockInicial,
            2m);
        var response = await Cliente.PostAsJsonAsync("/api/productos", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var producto = await response.Content.ReadFromJsonAsync<ProductoFiadoDto>(JsonOpciones);
        Assert.NotNull(producto);
        return producto!;
    }

    private async Task<VentaFiadoDto> CrearVentaFiadaAsync(
        Guid clienteFiadoId,
        Guid productoId,
        decimal cantidad)
    {
        var response = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaFiadoRequest(
                null,
                "Fiado",
                [new CrearVentaLineaFiadoRequest(productoId, cantidad)],
                clienteFiadoId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var venta = await response.Content.ReadFromJsonAsync<VentaFiadoDto>(JsonOpciones);
        Assert.NotNull(venta);
        return venta!;
    }

    [DockerFact]
    public async Task Get_SinCookie_Devuelve401()
    {
        using var anonimo = _fixture.Factory!.CreateClient();

        var clientes = await anonimo.GetAsync("/api/fiado/clientes");
        var movimientos = await anonimo.GetAsync("/api/fiado/movimientos");

        Assert.Equal(HttpStatusCode.Unauthorized, clientes.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, movimientos.StatusCode);
    }

    [DockerFact]
    public async Task Clientes_CrearActualizarCambiarEstadoYListarConValidaciones()
    {
        var nombre = NombreClienteUnico();
        var cliente = await CrearClienteAsync($"  {nombre}  ");
        Assert.Equal(nombre, cliente.Nombre);
        Assert.Equal("351 555-0100", cliente.Telefono);
        Assert.Equal(0m, cliente.Deuda);
        Assert.True(cliente.Activo);

        var duplicado = await Cliente.PostAsJsonAsync(
            "/api/fiado/clientes",
            new CrearClienteFiadoRequest(nombre, null));
        Assert.Equal(HttpStatusCode.BadRequest, duplicado.StatusCode);
        var errorDuplicado = await duplicado.Content.ReadFromJsonAsync<ErrorFiadoDto>(JsonOpciones);
        Assert.Equal("fiado_nombre_duplicado", errorDuplicado!.Code);

        var nombreNuevo = NombreClienteUnico("Cliente actualizado");
        var actualizar = await Cliente.PutAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}",
            new ActualizarClienteFiadoRequest(nombreNuevo, null));
        Assert.Equal(HttpStatusCode.OK, actualizar.StatusCode);
        var actualizado = await actualizar.Content.ReadFromJsonAsync<ClienteFiadoDto>(JsonOpciones);
        Assert.Equal(nombreNuevo, actualizado!.Nombre);
        Assert.Null(actualizado.Telefono);

        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);
        var desactivado = await desactivar.Content.ReadFromJsonAsync<ClienteFiadoDto>(JsonOpciones);
        Assert.False(desactivado!.Activo);

        var listado = await Cliente.GetFromJsonAsync<List<ClienteFiadoDto>>("/api/fiado/clientes", JsonOpciones);
        Assert.NotNull(listado);
        Assert.Contains(listado!, c => c.Id == cliente.Id && c.Nombre == nombreNuevo && !c.Activo);

        var inexistente = await Cliente.GetAsync($"/api/fiado/clientes/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [DockerFact]
    public async Task Pago_ActualizaDeudaRegistraMovimientoEIngresoDeCajaYValidaSaldo()
    {
        var producto = await CrearProductoAsync(precio: 1000m, stockInicial: 10m);
        var cliente = await CrearClienteAsync();
        var venta = await CrearVentaFiadaAsync(cliente.Id, producto.Id, 3m);
        Assert.Equal(3000m, venta.Total);

        var primerPago = await Cliente.PostAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}/pagos",
            new RegistrarPagoFiadoRequest(1000m, "Efectivo"));
        Assert.Equal(HttpStatusCode.Created, primerPago.StatusCode);
        var pago = await primerPago.Content.ReadFromJsonAsync<PagoFiadoDto>(JsonOpciones);
        Assert.NotNull(pago);
        Assert.Equal(2000m, pago!.Cliente.Deuda);
        Assert.Equal("Pago", pago.Movimiento.Tipo);
        Assert.Equal(1000m, pago.Movimiento.Monto);
        Assert.Equal(cliente.Nombre, pago.Movimiento.ClienteNombre);

        using (var scope = _fixture.Factory!.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();

            var movimientoFiado = await dbContext.MovimientosFiado
                .SingleAsync(x => x.Id == pago.Movimiento.Id);
            Assert.Equal(TipoMovimientoFiado.Pago, movimientoFiado.Tipo);
            Assert.Equal(1000m, movimientoFiado.Monto);
            Assert.Null(movimientoFiado.VentaId);

            var movimientoCaja = await dbContext.MovimientosCaja
                .SingleAsync(x => x.VentaId == null && x.Concepto.Contains(cliente.Nombre));
            Assert.Equal(TipoMovimientoCaja.Ingreso, movimientoCaja.Tipo);
            Assert.Equal(MedioPago.Efectivo, movimientoCaja.MedioPago);
            Assert.Equal(1000m, movimientoCaja.Monto);
        }

        var excede = await Cliente.PostAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}/pagos",
            new RegistrarPagoFiadoRequest(2000.01m, "Efectivo"));
        Assert.Equal(HttpStatusCode.BadRequest, excede.StatusCode);
        var errorExcede = await excede.Content.ReadFromJsonAsync<ErrorFiadoDto>(JsonOpciones);
        Assert.Equal("fiado_pago_excede_deuda", errorExcede!.Code);

        var pagoTotal = await Cliente.PostAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}/pagos",
            new RegistrarPagoFiadoRequest(2000m, "Tarjeta"));
        Assert.Equal(HttpStatusCode.Created, pagoTotal.StatusCode);
        var saldado = await pagoTotal.Content.ReadFromJsonAsync<PagoFiadoDto>(JsonOpciones);
        Assert.Equal(0m, saldado!.Cliente.Deuda);

        var anular = await Cliente.PostAsync($"/api/ventas/{venta.Id}/anular", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, anular.StatusCode);
        var errorAnular = await anular.Content.ReadFromJsonAsync<ErrorFiadoDto>(JsonOpciones);
        Assert.Equal("fiado_saldo_insuficiente_anulacion", errorAnular!.Code);

        var movimientos = await Cliente.GetFromJsonAsync<List<MovimientoFiadoDto>>(
            "/api/fiado/movimientos",
            JsonOpciones);
        Assert.NotNull(movimientos);
        Assert.Contains(movimientos!, m => m.Id == pago.Movimiento.Id && m.Tipo == "Pago");
        Assert.Contains(movimientos!, m => m.ClienteFiadoId == cliente.Id && m.Tipo == "VentaFiada");
    }

    [DockerFact]
    public async Task CrearCliente_DatosInvalidosYClienteInactivoNoPuedeComprarFiado()
    {
        var invalido = await Cliente.PostAsJsonAsync(
            "/api/fiado/clientes",
            new CrearClienteFiadoRequest("   ", null));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        var error = await invalido.Content.ReadFromJsonAsync<ErrorFiadoDto>(JsonOpciones);
        Assert.Equal("validation_error", error!.Code);

        var producto = await CrearProductoAsync(precio: 1000m, stockInicial: 5m);
        var cliente = await CrearClienteAsync();
        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/fiado/clientes/{cliente.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);

        var venta = await Cliente.PostAsJsonAsync(
            "/api/ventas",
            new CrearVentaFiadoRequest(
                null,
                "Fiado",
                [new CrearVentaLineaFiadoRequest(producto.Id, 1m)],
                cliente.Id));
        Assert.Equal(HttpStatusCode.BadRequest, venta.StatusCode);
        var errorVenta = await venta.Content.ReadFromJsonAsync<ErrorFiadoDto>(JsonOpciones);
        Assert.Equal("venta_cliente_fiado_inactivo", errorVenta!.Code);
    }

    private sealed record CrearProductoFiadoRequest(
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal StockInicial,
        decimal StockMinimo);

    private sealed record ProductoFiadoDto(Guid Id, string Nombre, decimal Stock);

    private sealed record CrearClienteFiadoRequest(
        string Nombre,
        string? Telefono);

    private sealed record ActualizarClienteFiadoRequest(
        string Nombre,
        string? Telefono);

    private sealed record ClienteFiadoDto(
        Guid Id,
        string Nombre,
        string? Telefono,
        decimal Deuda,
        bool Activo,
        DateTime FechaCreacionUtc,
        DateTime FechaActualizacionUtc);

    private sealed record RegistrarPagoFiadoRequest(decimal Monto, string MedioPago);

    private sealed record MovimientoFiadoDto(
        Guid Id,
        Guid ClienteFiadoId,
        string ClienteNombre,
        Guid? VentaId,
        string Tipo,
        decimal Monto,
        DateTime FechaUtc);

    private sealed record PagoFiadoDto(ClienteFiadoDto Cliente, MovimientoFiadoDto Movimiento);

    private sealed record CrearVentaLineaFiadoRequest(Guid ProductoId, decimal Cantidad);

    private sealed record CrearVentaFiadoRequest(
        string? Cliente,
        string MedioPago,
        List<CrearVentaLineaFiadoRequest> Lineas,
        Guid? ClienteFiadoId);

    private sealed record VentaFiadoDto(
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
        DateTime? FechaAnulacionUtc);

    private sealed record ErrorFiadoDto(string Code, string Message);
}
