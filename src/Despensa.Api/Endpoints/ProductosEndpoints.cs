using Despensa.Application.Productos.ActualizarProducto;
using Despensa.Application.Productos.CambiarEstadoProducto;
using Despensa.Application.Productos.CrearProducto;
using Despensa.Application.Productos.ExportarExcel;
using Despensa.Application.Productos.ImportarExcel;
using Despensa.Application.Productos.ObtenerProductoPorId;
using Despensa.Application.Productos.ObtenerProductos;
using Despensa.Domain.Common;
using Despensa.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class ProductosEndpoints
{
    private const long MaxExcelBytes = 10 * 1024 * 1024;
    private const int MaxExcelValue = 100;

    public static IEndpointRouteBuilder MapProductosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/productos")
            .WithTags("Productos")
            .RequireAuthorization();

        group.MapGet("", async (
                [FromQuery] string? busqueda,
                [FromQuery] string? categoria,
                [FromQuery] bool? soloBajoStock,
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerProductosHandler handler,
                CancellationToken cancellationToken) =>
            {
                var query = new ObtenerProductosQuery(busqueda, categoria, soloBajoStock ?? false);

                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(
                        query,
                        pagina,
                        tamanoPagina,
                        cancellationToken);
                    return Results.Ok(paginado);
                }

                var productos = await handler.HandleAsync(query, cancellationToken);
                return Results.Ok(productos);
            })
            .WithName("ListarProductos");

        group.MapGet("/{id:guid}", async (
                Guid id,
                ObtenerProductoPorIdHandler handler,
                CancellationToken cancellationToken) =>
            {
                var producto = await handler.HandleAsync(new ObtenerProductoPorIdQuery(id), cancellationToken);
                return Results.Ok(producto);
            })
            .WithName("ObtenerProducto");

        group.MapPost("", async (
                [FromBody] CrearProductoCommand command,
                CrearProductoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var producto = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/productos/{producto.Id}", producto);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CrearProducto");

        group.MapPut("/{id:guid}", async (
                Guid id,
                [FromBody] ActualizarProductoCommand command,
                ActualizarProductoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var producto = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(producto);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("ActualizarProducto");

        group.MapPatch("/{id:guid}/estado", async (
                Guid id,
                [FromBody] CambiarEstadoProductoCommand command,
                CambiarEstadoProductoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var producto = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(producto);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CambiarEstadoProducto");

        group.MapPost("/importar-excel", async (
                HttpRequest request,
                ImportarProductosExcelHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (!request.HasFormContentType)
                {
                    throw new BusinessRuleException(
                        "producto_excel_invalido",
                        "Enviá el archivo Excel como formulario multipart.");
                }

                var form = await request.ReadFormAsync(cancellationToken);
                var archivo = form.Files.GetFile("archivo") ?? form.Files.FirstOrDefault();

                if (archivo is null || archivo.Length == 0)
                {
                    throw new BusinessRuleException(
                        "producto_excel_invalido",
                        "Seleccioná un archivo Excel .xlsx para importar.");
                }

                if (archivo.Length > MaxExcelBytes)
                {
                    throw new BusinessRuleException(
                        "producto_excel_invalido",
                        "El archivo Excel supera el tamaño máximo permitido (10 MB).");
                }

                if (!string.Equals(Path.GetExtension(archivo.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    throw new BusinessRuleException(
                        "producto_excel_invalido",
                        "El archivo debe tener extensión .xlsx.");
                }

                await using var stream = archivo.OpenReadStream();
                var firma = new byte[2];
                var leidos = await stream.ReadAtLeastAsync(firma, firma.Length, throwOnEndOfStream: false, cancellationToken);
                if (leidos < 2 || firma[0] != 0x50 || firma[1] != 0x4B)
                {
                    throw new BusinessRuleException(
                        "producto_excel_invalido",
                        "El archivo no es un Excel .xlsx válido.");
                }

                if (stream.CanSeek)
                {
                    stream.Position = 0;
                }

                var resultado = await handler.HandleAsync(stream, cancellationToken);
                return Results.Ok(resultado);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithMetadata(new RequestSizeLimitAttribute(MaxExcelBytes))
            .WithFormOptions(
                valueCountLimit: MaxExcelValue,
                multipartBodyLengthLimit: MaxExcelBytes)
            .WithName("ImportarProductosExcel");

        group.MapGet("/exportar-excel", async (
                ExportarProductosExcelHandler handler,
                CancellationToken cancellationToken) =>
            {
                var archivo = await handler.HandleAsync(cancellationToken);
                return Results.File(
                    archivo.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.NombreArchivo);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("ExportarProductosExcel");

        return app;
    }
}
