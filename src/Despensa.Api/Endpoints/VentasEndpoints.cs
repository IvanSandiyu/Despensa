using Despensa.Application.Ventas.AnularVenta;
using Despensa.Application.Ventas.CrearVenta;
using Despensa.Application.Ventas.ObtenerVentaPorId;
using Despensa.Application.Ventas.ObtenerVentas;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class VentasEndpoints
{
    public static IEndpointRouteBuilder MapVentasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ventas")
            .WithTags("Ventas y caja")
            .RequireAuthorization();

        group.MapGet("", async (
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerVentasHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(pagina, tamanoPagina, cancellationToken);
                    return Results.Ok(paginado);
                }

                var ventas = await handler.HandleAsync(new ObtenerVentasQuery(), cancellationToken);
                return Results.Ok(ventas);
            })
            .WithName("ListarVentas");

        group.MapGet("/{id:guid}", async (
                Guid id,
                ObtenerVentaPorIdHandler handler,
                CancellationToken cancellationToken) =>
            {
                var venta = await handler.HandleAsync(new ObtenerVentaPorIdQuery(id), cancellationToken);
                return Results.Ok(venta);
            })
            .WithName("ObtenerVenta");

        group.MapPost("", async (
                [FromBody] CrearVentaCommand command,
                CrearVentaHandler handler,
                CancellationToken cancellationToken) =>
            {
                var venta = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/ventas/{venta.Id}", venta);
            })
            .WithName("CrearVenta");

        group.MapPost("/{id:guid}/anular", async (
                Guid id,
                AnularVentaHandler handler,
                CancellationToken cancellationToken) =>
            {
                var venta = await handler.HandleAsync(new AnularVentaCommand(id), cancellationToken);
                return Results.Ok(venta);
            })
            .WithName("AnularVenta");

        return app;
    }
}
