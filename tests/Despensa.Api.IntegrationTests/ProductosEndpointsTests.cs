using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Despensa.Api.IntegrationTests;

[Collection(ProductosApiCollection.NombreColeccion)]
public sealed class ProductosEndpointsTests
{
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    private readonly ProductosApiFixture _fixture;

    public ProductosEndpointsTests(ProductosApiFixture fixture)
    {
        _fixture = fixture;
    }

    private HttpClient Cliente => _fixture.Client!;

    private static string CodigoUnico()
    {
        return $"T{Guid.NewGuid():N}"[..14].ToUpperInvariant();
    }

    private async Task<ProductoDto> CrearProductoAsync(
        string? nombre = null,
        string? codigoBarras = null,
        string categoria = "Almacén",
        decimal precio = 1850.50m,
        string tipoVenta = "Unidad",
        decimal stockInicial = 10m,
        decimal stockMinimo = 3m)
    {
        var request = new CrearProductoRequest(
            nombre ?? $"Producto de prueba {Guid.NewGuid():N}",
            codigoBarras ?? CodigoUnico(),
            categoria,
            precio,
            tipoVenta,
            stockInicial,
            stockMinimo);

        var response = await Cliente.PostAsJsonAsync("/api/productos", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var producto = await response.Content.ReadFromJsonAsync<ProductoDto>(JsonOpciones);
        Assert.NotNull(producto);
        return producto!;
    }

    [DockerFact]
    public async Task Get_SinCookie_Devuelve401()
    {
        using var anonimo = _fixture.Factory!.CreateClient();

        var response = await anonimo.GetAsync("/api/productos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [DockerFact]
    public async Task Post_CreaProductoYApareceEnListadoBusquedaYPorId()
    {
        var codigo = CodigoUnico();
        var request = new CrearProductoRequest(
            "Galletitas Pepas 300 g",
            codigo,
            "Almacén",
            1850.50m,
            "Unidad",
            10m,
            3m);

        var response = await Cliente.PostAsJsonAsync("/api/productos", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<ProductoDto>(JsonOpciones);
        Assert.NotNull(creado);
        Assert.NotEqual(Guid.Empty, creado!.Id);
        Assert.Equal("Galletitas Pepas 300 g", creado.Nombre);
        Assert.Equal(codigo, creado.CodigoBarras);
        Assert.Equal("Almacén", creado.Categoria);
        Assert.Equal(1850.50m, creado.Precio);
        Assert.Equal("Unidad", creado.TipoVenta);
        Assert.Equal(10m, creado.Stock);
        Assert.Equal(3m, creado.StockMinimo);
        Assert.True(creado.Activo);
        Assert.Equal($"/api/productos/{creado.Id}", response.Headers.Location?.ToString());

        var listado = await Cliente.GetFromJsonAsync<List<ProductoDto>>(
            $"/api/productos?busqueda={Uri.EscapeDataString(codigo)}",
            JsonOpciones);
        Assert.NotNull(listado);
        var encontrado = Assert.Single(listado!, p => p.Id == creado.Id);
        Assert.Equal("Galletitas Pepas 300 g", encontrado.Nombre);

        var porId = await Cliente.GetFromJsonAsync<ProductoDto>($"/api/productos/{creado.Id}", JsonOpciones);
        Assert.NotNull(porId);
        Assert.Equal(creado.Id, porId!.Id);
        Assert.Equal(codigo, porId.CodigoBarras);
    }

    [DockerFact]
    public async Task Post_CodigoDeBarrasDuplicado_Devuelve400ConCodigoDeNegocio()
    {
        var codigo = CodigoUnico();
        await CrearProductoAsync(codigoBarras: codigo);

        var response = await Cliente.PostAsJsonAsync(
            "/api/productos",
            new CrearProductoRequest("Otro producto", codigo, "Almacén", 100m, "Unidad", 1m, 1m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.NotNull(error);
        Assert.Equal("producto_codigo_barras_duplicado", error!.Code);
        Assert.Contains(codigo, error.Message);
    }

    [DockerFact]
    public async Task Post_DatosInvalidos_Devuelve400ValidationError()
    {
        var response = await Cliente.PostAsJsonAsync(
            "/api/productos",
            new CrearProductoRequest(string.Empty, null, "Almacén", 0m, "Unidad", -5m, 0m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.NotNull(error);
        Assert.Equal("validation_error", error!.Code);
        Assert.Contains("precio", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [DockerFact]
    public async Task Put_ActualizaElProductoYConservaElStock()
    {
        var creado = await CrearProductoAsync(stockInicial: 10m);
        var request = new ActualizarProductoRequest(
            "Galletitas Pepas 300 g (editado)",
            creado.CodigoBarras,
            "Almacén",
            1999.99m,
            "Peso",
            2.5m);

        var response = await Cliente.PutAsJsonAsync($"/api/productos/{creado.Id}", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actualizado = await response.Content.ReadFromJsonAsync<ProductoDto>(JsonOpciones);
        Assert.NotNull(actualizado);
        Assert.Equal(creado.Id, actualizado!.Id);
        Assert.Equal("Galletitas Pepas 300 g (editado)", actualizado.Nombre);
        Assert.Equal(1999.99m, actualizado.Precio);
        Assert.Equal("Peso", actualizado.TipoVenta);
        Assert.Equal(2.5m, actualizado.StockMinimo);
        Assert.Equal(10m, actualizado.Stock);

        var releido = await Cliente.GetFromJsonAsync<ProductoDto>($"/api/productos/{creado.Id}", JsonOpciones);
        Assert.NotNull(releido);
        Assert.Equal("Galletitas Pepas 300 g (editado)", releido!.Nombre);
        Assert.Equal(10m, releido.Stock);
    }

    [DockerFact]
    public async Task Put_ConCodigoDeBarrasDeOtroProducto_Devuelve400()
    {
        var primero = await CrearProductoAsync();
        var segundo = await CrearProductoAsync();

        var response = await Cliente.PutAsJsonAsync(
            $"/api/productos/{primero.Id}",
            new ActualizarProductoRequest(
                primero.Nombre,
                segundo.CodigoBarras,
                primero.Categoria,
                primero.Precio,
                primero.TipoVenta,
                primero.StockMinimo));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("producto_codigo_barras_duplicado", error!.Code);
    }

    [DockerFact]
    public async Task Patch_Estado_DesactivaYReactivaElProducto()
    {
        var creado = await CrearProductoAsync();

        var desactivar = await Cliente.PatchAsJsonAsync(
            $"/api/productos/{creado.Id}/estado",
            new { activo = false });
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);
        var inactivo = await desactivar.Content.ReadFromJsonAsync<ProductoDto>(JsonOpciones);
        Assert.False(inactivo!.Activo);

        var reactivar = await Cliente.PatchAsJsonAsync(
            $"/api/productos/{creado.Id}/estado",
            new { activo = true });
        Assert.Equal(HttpStatusCode.OK, reactivar.StatusCode);
        var activo = await reactivar.Content.ReadFromJsonAsync<ProductoDto>(JsonOpciones);
        Assert.True(activo!.Activo);
    }

    [DockerFact]
    public async Task Get_FiltraSoloStockBajo()
    {
        var codigo = CodigoUnico();
        var creado = await CrearProductoAsync(codigoBarras: codigo, stockInicial: 1m, stockMinimo: 5m);

        var bajos = await Cliente.GetFromJsonAsync<List<ProductoDto>>(
            $"/api/productos?busqueda={codigo}&soloBajoStock=true",
            JsonOpciones);
        Assert.NotNull(bajos);
        Assert.Contains(bajos!, p => p.Id == creado.Id);

        var actualizar = new ActualizarProductoRequest(
            creado.Nombre,
            creado.CodigoBarras,
            creado.Categoria,
            creado.Precio,
            creado.TipoVenta,
            0m);
        var update = await Cliente.PutAsJsonAsync($"/api/productos/{creado.Id}", actualizar);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var sinBajos = await Cliente.GetFromJsonAsync<List<ProductoDto>>(
            $"/api/productos?busqueda={codigo}&soloBajoStock=true",
            JsonOpciones);
        Assert.NotNull(sinBajos);
        Assert.Empty(sinBajos!);
    }

    [DockerFact]
    public async Task ProductoInexistente_Devuelve404()
    {
        var id = Guid.NewGuid();

        var get = await Cliente.GetAsync($"/api/productos/{id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        var errorGet = await get.Content.ReadFromJsonAsync<ErrorDto>(JsonOpciones);
        Assert.Equal("not_found", errorGet!.Code);

        var put = await Cliente.PutAsJsonAsync(
            $"/api/productos/{id}",
            new ActualizarProductoRequest("Producto", null, "Almacén", 10m, "Unidad", 0m));
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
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

    public sealed record ProductoDto(
        Guid Id,
        string Nombre,
        string? CodigoBarras,
        string Categoria,
        decimal Precio,
        string TipoVenta,
        decimal Stock,
        decimal StockMinimo,
        bool Activo);

    public sealed record ErrorDto(string Code, string Message);
}
