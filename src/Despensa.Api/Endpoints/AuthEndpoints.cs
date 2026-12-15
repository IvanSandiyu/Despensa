using System.Security.Claims;
using Despensa.Application.Autenticacion.IniciarSesion;
using Despensa.Infrastructure.Autenticacion;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Despensa.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth");

        group.MapPost("/login", async (
                [FromBody] IniciarSesionCommand command,
                IniciarSesionHandler handler,
                HttpContext httpContext,
                IOptions<JwtOptions> jwtOptions,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(command, cancellationToken);

                httpContext.Response.Cookies.Append(AuthCookieDefaults.CookieName, result.Token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = httpContext.Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    MaxAge = TimeSpan.FromMinutes(jwtOptions.Value.ExpirationMinutes)
                });

                return Results.Ok(new
                {
                    usuarioId = result.UsuarioId,
                    nombre = result.Nombre,
                    email = result.Email,
                    rol = result.Rol
                });
            })
            .WithName("IniciarSesion")
            .RequireRateLimiting("auth")
            .AllowAnonymous();

        group.MapPost("/logout", (HttpContext httpContext) =>
            {
                httpContext.Response.Cookies.Delete(AuthCookieDefaults.CookieName, new CookieOptions
                {
                    Path = "/",
                    Secure = httpContext.Request.IsHttps,
                    SameSite = SameSiteMode.Lax
                });

                return Results.NoContent();
            })
            .WithName("CerrarSesion")
            .AllowAnonymous();

        group.MapGet("/me", (HttpContext httpContext) =>
            {
                var user = httpContext.User;
                return Results.Ok(new
                {
                    usuarioId = user.FindFirstValue(ClaimTypes.NameIdentifier),
                    nombre = user.Identity?.Name,
                    email = user.FindFirstValue(ClaimTypes.Email),
                    rol = user.FindFirstValue(ClaimTypes.Role)
                });
            })
            .WithName("SesionActual")
            .RequireAuthorization();

        return app;
    }
}

