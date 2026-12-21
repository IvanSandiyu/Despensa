using System.Net;
using System.Text.Json;
using Despensa.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Despensa.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, code, message) = exception switch
        {
            UnauthorizedDomainException ex => (HttpStatusCode.Unauthorized, ex.Code, ex.Message),
            NotFoundException ex => (HttpStatusCode.NotFound, ex.Code, ex.Message),
            BusinessRuleException ex => (HttpStatusCode.BadRequest, ex.Code, ex.Message),
            InvalidDataException ex => (HttpStatusCode.BadRequest, "archivo_invalido", ex.Message),
            BadHttpRequestException ex => ex.StatusCode == StatusCodes.Status413PayloadTooLarge
                ? (HttpStatusCode.RequestEntityTooLarge, "archivo_demasiado_grande",
                    "El archivo supera el tamaño máximo permitido (10 MB).")
                : (HttpStatusCode.BadRequest, "solicitud_invalida", "La solicitud no es válida."),
            ValidationException ex => (HttpStatusCode.BadRequest, "validation_error", string.Join(" ", ex.Errors.Select(e => e.ErrorMessage))),
            _ => (HttpStatusCode.InternalServerError, "internal_error", "Ocurrió un error inesperado.")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Error no controlado");
        }
        else
        {
            _logger.LogWarning(exception, "Error de negocio: {Code}", code);
        }

        httpContext.Response.StatusCode = (int)statusCode;
        httpContext.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new { code, message });
        await httpContext.Response.WriteAsync(payload, cancellationToken);
        return true;
    }
}
