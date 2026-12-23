using Despensa.Application.Fiado.ActualizarClienteFiado;
using Despensa.Application.Fiado.CambiarEstadoClienteFiado;
using Despensa.Application.Fiado.CondonarDeudaFiado;
using Despensa.Application.Fiado.CrearClienteFiado;
using Despensa.Application.Fiado.ObtenerClienteFiadoPorId;
using Despensa.Application.Fiado.ObtenerClientesFiado;
using Despensa.Application.Fiado.ObtenerMovimientosFiado;
using Despensa.Application.Fiado.RegistrarPagoFiado;
using Despensa.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace Despensa.Api.Endpoints;

public static class FiadoEndpoints
{
    public static IEndpointRouteBuilder MapFiadoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/fiado")
            .WithTags("Fiado")
            .RequireAuthorization();

        group.MapGet("/clientes", async (
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerClientesFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(pagina, tamanoPagina, cancellationToken);
                    return Results.Ok(paginado);
                }

                var clientes = await handler.HandleAsync(new ObtenerClientesFiadoQuery(), cancellationToken);
                return Results.Ok(clientes);
            })
            .WithName("ListarClientesFiado");

        group.MapGet("/clientes/{id:guid}", async (
                Guid id,
                ObtenerClienteFiadoPorIdHandler handler,
                CancellationToken cancellationToken) =>
            {
                var cliente = await handler.HandleAsync(new ObtenerClienteFiadoPorIdQuery(id), cancellationToken);
                return Results.Ok(cliente);
            })
            .WithName("ObtenerClienteFiado");

        group.MapPost("/clientes", async (
                [FromBody] CrearClienteFiadoCommand command,
                CrearClienteFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var cliente = await handler.HandleAsync(command, cancellationToken);
                return Results.Created($"/api/fiado/clientes/{cliente.Id}", cliente);
            })
            .WithName("CrearClienteFiado");

        group.MapPut("/clientes/{id:guid}", async (
                Guid id,
                [FromBody] ActualizarClienteFiadoCommand command,
                ActualizarClienteFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var cliente = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(cliente);
            })
            .WithName("ActualizarClienteFiado");

        group.MapPatch("/clientes/{id:guid}/estado", async (
                Guid id,
                [FromBody] CambiarEstadoClienteFiadoCommand command,
                CambiarEstadoClienteFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var cliente = await handler.HandleAsync(command with { Id = id }, cancellationToken);
                return Results.Ok(cliente);
            })
            .WithName("CambiarEstadoClienteFiado");

        group.MapPost("/clientes/{id:guid}/pagos", async (
                Guid id,
                [FromBody] RegistrarPagoFiadoCommand command,
                RegistrarPagoFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var resultado = await handler.HandleAsync(
                    command with { ClienteFiadoId = id },
                    cancellationToken);
                return Results.Created($"/api/fiado/clientes/{id}", resultado);
            })
            .WithName("RegistrarPagoFiado");

        group.MapPost("/clientes/{id:guid}/condonar", async (
                Guid id,
                CondonarDeudaFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                var resultado = await handler.HandleAsync(
                    new CondonarDeudaFiadoCommand(id),
                    cancellationToken);
                return Results.Ok(resultado);
            })
            .RequireAuthorization(policy => policy.RequireRole(nameof(RolUsuario.Admin)))
            .WithName("CondonarDeudaFiado");

        group.MapGet("/movimientos", async (
                [FromQuery] int? pagina,
                [FromQuery] int? tamanoPagina,
                ObtenerMovimientosFiadoHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (pagina.HasValue || tamanoPagina.HasValue)
                {
                    var paginado = await handler.HandlePaginadoAsync(pagina, tamanoPagina, cancellationToken);
                    return Results.Ok(paginado);
                }

                var movimientos = await handler.HandleAsync(new ObtenerMovimientosFiadoQuery(), cancellationToken);
                return Results.Ok(movimientos);
            })
            .WithName("ListarMovimientosFiado");

        return app;
    }
}
