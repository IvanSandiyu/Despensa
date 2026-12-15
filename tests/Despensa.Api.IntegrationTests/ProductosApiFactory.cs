using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Despensa.Api.IntegrationTests;

public sealed class ProductosApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // La cadena de conexión al contenedor, la clave JWT y el seed se inyectan como
        // variables de entorno en el fixture antes de crear el host, para que Program
        // las lea al registrar los servicios.
        builder.UseEnvironment("Development");
    }
}
