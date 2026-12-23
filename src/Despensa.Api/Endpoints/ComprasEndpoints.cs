using Despensa.Application.Compras.CrearCompra;
using Despensa.Application.Compras.ObtenerCompraPorId;
using Despensa.Application.Compras.ObtenerCompras;
using Despensa.Application.Compras.RecibirCompra;
using Despensa.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class ComprasEndpoints
{
    public static IEndpointRouteBuilder MapComprasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/compras")
            .WithTags("Compras")
            .RequireAuthorization();

        group.MapGet("", async (
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerComprasHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(pagina, tamanoPagina, cancellationToken);
                    return Results.Ok(paginado);
                }

                var compras = await handler.HandleAsync(new ObtenerComprasQuery(), cancellationToken);
                return Results.Ok(compras);
            })
            .WithName("ListarCompras");

        group.MapGet("/{id:guid}", async (
                Guid id,
                ObtenerCompraPorIdHandler handler,
                CancellationToken cancellationToken) =>
            {
                var compra = await handler.HandleAsync(new ObtenerCompraPorIdQuery(id), cancellationToken);
                return Results.Ok(compra);
            })
            .WithName("ObtenerCompra");

        group.MapPost("", async (
                [FromBody] CrearCompraCommand command,
                CrearCompraHandler handler,
                CancellationToken cancellationToken) =>
            {
                var compra = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/compras/{compra.Id}", compra);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CrearCompra");

        group.MapPost("/{id:guid}/recibir", async (
                Guid id,
                RecibirCompraHandler handler,
                CancellationToken cancellationToken) =>
            {
                var compra = await handler.HandleAsync(new RecibirCompraCommand(id), cancellationToken);
                return Results.Ok(compra);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("RecibirCompra");

        return app;
    }
}
