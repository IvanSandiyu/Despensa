using Despensa.Application.Proveedores.ActualizarProveedor;
using Despensa.Application.Proveedores.CambiarEstadoProveedor;
using Despensa.Application.Proveedores.CrearProveedor;
using Despensa.Application.Proveedores.ObtenerProveedorPorId;
using Despensa.Application.Proveedores.ObtenerProveedores;
using Despensa.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class ProveedoresEndpoints
{
    public static IEndpointRouteBuilder MapProveedoresEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/proveedores")
            .WithTags("Proveedores")
            .RequireAuthorization();

        group.MapGet("", async (
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerProveedoresHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(pagina, tamanoPagina, cancellationToken);
                    return Results.Ok(paginado);
                }

                var proveedores = await handler.HandleAsync(new ObtenerProveedoresQuery(), cancellationToken);
                return Results.Ok(proveedores);
            })
            .WithName("ListarProveedores");

        group.MapGet("/{id:guid}", async (
                Guid id,
                ObtenerProveedorPorIdHandler handler,
                CancellationToken cancellationToken) =>
            {
                var proveedor = await handler.HandleAsync(new ObtenerProveedorPorIdQuery(id), cancellationToken);
                return Results.Ok(proveedor);
            })
            .WithName("ObtenerProveedor");

        group.MapPost("", async (
                [FromBody] CrearProveedorCommand command,
                CrearProveedorHandler handler,
                CancellationToken cancellationToken) =>
            {
                var proveedor = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/proveedores/{proveedor.Id}", proveedor);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CrearProveedor");

        group.MapPut("/{id:guid}", async (
                Guid id,
                [FromBody] ActualizarProveedorCommand command,
                ActualizarProveedorHandler handler,
                CancellationToken cancellationToken) =>
            {
                var proveedor = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(proveedor);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("ActualizarProveedor");

        group.MapPatch("/{id:guid}/estado", async (
                Guid id,
                [FromBody] CambiarEstadoProveedorCommand command,
                CambiarEstadoProveedorHandler handler,
                CancellationToken cancellationToken) =>
            {
                var proveedor = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(proveedor);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CambiarEstadoProveedor");

        return app;
    }
}
