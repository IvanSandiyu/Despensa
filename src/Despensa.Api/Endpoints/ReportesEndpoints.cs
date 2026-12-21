using Despensa.Application.Reportes.ObtenerResumenNegocio;

namespace Despensa.Api.Endpoints;

public static class ReportesEndpoints
{
    public static IEndpointRouteBuilder MapReportesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reportes")
            .WithTags("Reportes")
            .RequireAuthorization();

        group.MapGet("/resumen", async (
                ObtenerResumenNegocioHandler handler,
                CancellationToken cancellationToken) =>
            {
                var resumen = await handler.HandleAsync(cancellationToken);
                return Results.Ok(resumen);
            })
            .WithName("ObtenerResumenNegocio");

        return app;
    }
}
