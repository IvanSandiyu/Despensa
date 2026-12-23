using Despensa.Application.Stock.ObtenerMovimientosStock;
using Despensa.Application.Stock.ObtenerResumenStock;
using Despensa.Application.Stock.RegistrarAjusteStock;
using Despensa.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stock")
            .WithTags("Stock")
            .RequireAuthorization();

        group.MapGet("/movimientos", async (
                [FromQuery] string? busqueda,
                [FromQuery] string? tipo,
                [FromQuery] int pagina,
                [FromQuery] int tamanoPagina,
                ObtenerMovimientosStockHandler handler,
                CancellationToken cancellationToken) =>
            {
                var movimientos = await handler.HandleAsync(
                    new ObtenerMovimientosStockQuery(
                        busqueda,
                        tipo,
                        pagina <= 0 ? 1 : pagina,
                        tamanoPagina <= 0 ? 25 : tamanoPagina),
                    cancellationToken);

                return Results.Ok(movimientos);
            })
            .WithName("ListarMovimientosStock");

        group.MapGet("/resumen", async (
                ObtenerResumenStockHandler handler,
                CancellationToken cancellationToken) =>
            {
                var resumen = await handler.HandleAsync(cancellationToken);
                return Results.Ok(resumen);
            })
            .WithName("ObtenerResumenStock");

        group.MapPost("/ajustes", async (
                [FromBody] RegistrarAjusteStockCommand command,
                RegistrarAjusteStockHandler handler,
                CancellationToken cancellationToken) =>
            {
                var movimiento = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/stock/movimientos/{movimiento.Id}", movimiento);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("RegistrarAjusteStock");

        return app;
    }
}
