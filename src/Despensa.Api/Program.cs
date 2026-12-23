using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Despensa.Api.Endpoints;
using Despensa.Api.Middleware;
using Despensa.Application;
using Despensa.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").GetChildren()
    .Select(x => x.Value?.Trim().TrimEnd('/'))
    .Where(x => !string.IsNullOrWhiteSpace(x))
    .Select(x => x!)
    .ToArray();

if (allowedOrigins.Any(origen => origen == "*" || !Uri.TryCreate(origen, UriKind.Absolute, out var uri) ||
    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
{
    throw new InvalidOperationException(
        "Cors:Origins debe contener orígenes absolutos http/https explícitos (no se permite '*').");
}

if (allowedOrigins.Length == 0)
{
    if (builder.Environment.IsDevelopment())
    {
        allowedOrigins = ["http://localhost:4200"];
    }
    else
    {
        throw new InvalidOperationException(
            "Configurá Cors:Origins con los orígenes permitidos del frontend.");
    }
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PUT", "PATCH", "OPTIONS")
            .WithHeaders("Content-Type")
            .AllowCredentials();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddOpenApi();

var app = builder.Build();

await app.Services.SeedDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseSecurityHeaders();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapProductosEndpoints();
app.MapVentasEndpoints();
app.MapFiadoEndpoints();
app.MapProveedoresEndpoints();
app.MapComprasEndpoints();
app.MapStockEndpoints();
app.MapReportesEndpoints();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health")
    .AllowAnonymous();

if (Directory.Exists(app.Environment.WebRootPath))
{
    var indexPath = Path.Combine(app.Environment.WebRootPath, "index.html");
    if (File.Exists(indexPath))
    {
        app.MapFallback("{*path:nonfile}", (HttpContext context) =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                return Results.NotFound();
            }

            return Results.File(indexPath, "text/html; charset=utf-8");
        });
    }
}

app.Run();

public partial class Program;

