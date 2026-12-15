using Despensa.Application.Autenticacion.IniciarSesion;
using Despensa.Application.Productos.ActualizarProducto;
using Despensa.Application.Productos.CambiarEstadoProducto;
using Despensa.Application.Productos.CrearProducto;
using Despensa.Application.Productos.ObtenerProductoPorId;
using Despensa.Application.Productos.ObtenerProductos;
using Despensa.Application.Ventas.AnularVenta;
using Despensa.Application.Ventas.CrearVenta;
using Despensa.Application.Ventas.ObtenerVentaPorId;
using Despensa.Application.Ventas.ObtenerVentas;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Despensa.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IniciarSesionHandler>();
        services.AddScoped<IValidator<IniciarSesionCommand>, IniciarSesionValidator>();

        // Productos
        services.AddScoped<CrearProductoHandler>();
        services.AddScoped<IValidator<CrearProductoCommand>, CrearProductoValidator>();

        services.AddScoped<ActualizarProductoHandler>();
        services.AddScoped<IValidator<ActualizarProductoCommand>, ActualizarProductoValidator>();

        services.AddScoped<CambiarEstadoProductoHandler>();
        services.AddScoped<IValidator<CambiarEstadoProductoCommand>, CambiarEstadoProductoValidator>();

        services.AddScoped<ObtenerProductosHandler>();
        services.AddScoped<ObtenerProductoPorIdHandler>();

        // Ventas y caja
        services.AddScoped<CrearVentaHandler>();
        services.AddScoped<IValidator<CrearVentaCommand>, CrearVentaValidator>();

        services.AddScoped<AnularVentaHandler>();
        services.AddScoped<IValidator<AnularVentaCommand>, AnularVentaValidator>();

        services.AddScoped<ObtenerVentasHandler>();
        services.AddScoped<ObtenerVentaPorIdHandler>();

        return services;
    }
}
