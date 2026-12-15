using Despensa.Application.Productos.ActualizarProducto;
using Despensa.Application.Productos.CambiarEstadoProducto;
using Despensa.Application.Productos.CrearProducto;
using Despensa.Application.Productos.ObtenerProductoPorId;
using Despensa.Application.Productos.ObtenerProductos;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class ProductosEndpoints
{
    public static IEndpointRouteBuilder MapProductosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/productos")
            .WithTags("Productos")
            .RequireAuthorization();

        group.MapGet("", async (
                [FromQuery] string? busqueda,
                [FromQuery] string? categoria,
                [FromQuery] bool? soloBajoStock,
                ObtenerProductosHandler handler,
                CancellationToken cancellationToken) =>
            {
                var productos = await handler.HandleAsync(
                    new ObtenerProductosQuery(busqueda, categoria, soloBajoStock ?? false),
                    cancellationToken);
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
            .WithName("CambiarEstadoProducto");

        return app;
    }
}
