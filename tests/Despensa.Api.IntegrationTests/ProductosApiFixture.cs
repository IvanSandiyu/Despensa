using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace Despensa.Api.IntegrationTests;

public sealed class ProductosApiFixture : IAsyncLifetime
{
    private readonly Dictionary<string, string?> _variablesAnteriores = new();
    private MsSqlContainer? _contenedor;
    private bool _entornoPreparado;

    public ProductosApiFactory? Factory { get; private set; }

    public HttpClient? Client { get; private set; }

    public async Task InitializeAsync()
    {
        if (!DockerDisponible.EstaDisponible)
        {
            return;
        }

        _contenedor = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();
        await _contenedor.StartAsync();

        var variables = new Dictionary<string, string?>
        {
            ["ConnectionStrings__DefaultConnection"] = _contenedor.GetConnectionString(),
            ["Jwt__Key"] = "IntegrationTests-Super-Secret-Key-Only-For-Tests-2026!",
            ["Jwt__Issuer"] = "Despensa.Api.Tests",
            ["Jwt__Audience"] = "Despensa.Web.Tests",
            ["Seed__DemoProducts"] = "false"
        };

        foreach (var (clave, valor) in variables)
        {
            _variablesAnteriores[clave] = Environment.GetEnvironmentVariable(clave);
            Environment.SetEnvironmentVariable(clave, valor);
        }
        _entornoPreparado = true;

        Factory = new ProductosApiFactory();
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        var login = await Client.PostAsJsonAsync("/api/auth/login", new { usuario = "admin", password = "Admin1234!" });
        login.EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        if (_entornoPreparado)
        {
            foreach (var (clave, valor) in _variablesAnteriores)
            {
                Environment.SetEnvironmentVariable(clave, valor);
            }
        }

        if (_contenedor is not null)
        {
            await _contenedor.DisposeAsync();
        }
    }
}

[CollectionDefinition(NombreColeccion)]
public sealed class ProductosApiCollection : ICollectionFixture<ProductosApiFixture>
{
    public const string NombreColeccion = "Productos API (SQL Server)";
}
