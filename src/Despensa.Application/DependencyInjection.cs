using Despensa.Application.Autenticacion.IniciarSesion;
using Despensa.Application.Compras.CrearCompra;
using Despensa.Application.Compras.ObtenerCompraPorId;
using Despensa.Application.Compras.ObtenerCompras;
using Despensa.Application.Compras.RecibirCompra;
using Despensa.Application.Fiado.ActualizarClienteFiado;
using Despensa.Application.Fiado.CambiarEstadoClienteFiado;
using Despensa.Application.Fiado.CondonarDeudaFiado;
using Despensa.Application.Fiado.CrearClienteFiado;
using Despensa.Application.Fiado.ObtenerClienteFiadoPorId;
using Despensa.Application.Fiado.ObtenerClientesFiado;
using Despensa.Application.Fiado.ObtenerMovimientosFiado;
using Despensa.Application.Fiado.RegistrarPagoFiado;
using Despensa.Application.Productos.ActualizarProducto;
using Despensa.Application.Productos.CambiarEstadoProducto;
using Despensa.Application.Productos.CrearProducto;
using Despensa.Application.Productos.Excel;
using Despensa.Application.Productos.ExportarExcel;
using Despensa.Application.Productos.ImportarExcel;
using Despensa.Application.Productos.ObtenerProductoPorId;
using Despensa.Application.Productos.ObtenerProductos;
using Despensa.Application.Proveedores.ActualizarProveedor;
using Despensa.Application.Proveedores.CambiarEstadoProveedor;
using Despensa.Application.Proveedores.CrearProveedor;
using Despensa.Application.Proveedores.ObtenerProveedorPorId;
using Despensa.Application.Proveedores.ObtenerProveedores;
using Despensa.Application.Reportes.ObtenerResumenNegocio;
using Despensa.Application.Stock.ObtenerMovimientosStock;
using Despensa.Application.Stock.ObtenerResumenStock;
using Despensa.Application.Stock.RegistrarAjusteStock;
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
        services.AddSingleton(TimeProvider.System);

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

        services.AddSingleton<IProductoExcelReader, ProductoExcelReader>();
        services.AddSingleton<IProductoExcelWriter, ProductoExcelWriter>();
        services.AddScoped<ImportarProductosExcelHandler>();
        services.AddScoped<ExportarProductosExcelHandler>();

        // Ventas y caja
        services.AddScoped<CrearVentaHandler>();
        services.AddScoped<IValidator<CrearVentaCommand>, CrearVentaValidator>();

        services.AddScoped<AnularVentaHandler>();
        services.AddScoped<IValidator<AnularVentaCommand>, AnularVentaValidator>();

        services.AddScoped<ObtenerVentasHandler>();
        services.AddScoped<ObtenerVentaPorIdHandler>();

        services.AddScoped<ObtenerResumenNegocioHandler>();

        // Fiado
        services.AddScoped<CrearClienteFiadoHandler>();
        services.AddScoped<IValidator<CrearClienteFiadoCommand>, CrearClienteFiadoValidator>();

        services.AddScoped<ActualizarClienteFiadoHandler>();
        services.AddScoped<IValidator<ActualizarClienteFiadoCommand>, ActualizarClienteFiadoValidator>();

        services.AddScoped<CambiarEstadoClienteFiadoHandler>();
        services.AddScoped<IValidator<CambiarEstadoClienteFiadoCommand>, CambiarEstadoClienteFiadoValidator>();

        services.AddScoped<ObtenerClientesFiadoHandler>();
        services.AddScoped<ObtenerClienteFiadoPorIdHandler>();

        services.AddScoped<RegistrarPagoFiadoHandler>();
        services.AddScoped<IValidator<RegistrarPagoFiadoCommand>, RegistrarPagoFiadoValidator>();

        services.AddScoped<CondonarDeudaFiadoHandler>();
        services.AddScoped<IValidator<CondonarDeudaFiadoCommand>, CondonarDeudaFiadoValidator>();

        services.AddScoped<ObtenerMovimientosFiadoHandler>();

        // Proveedores
        services.AddScoped<CrearProveedorHandler>();
        services.AddScoped<IValidator<CrearProveedorCommand>, CrearProveedorValidator>();

        services.AddScoped<ActualizarProveedorHandler>();
        services.AddScoped<IValidator<ActualizarProveedorCommand>, ActualizarProveedorValidator>();

        services.AddScoped<CambiarEstadoProveedorHandler>();
        services.AddScoped<IValidator<CambiarEstadoProveedorCommand>, CambiarEstadoProveedorValidator>();

        services.AddScoped<ObtenerProveedoresHandler>();
        services.AddScoped<ObtenerProveedorPorIdHandler>();

        // Compras
        services.AddScoped<CrearCompraHandler>();
        services.AddScoped<IValidator<CrearCompraCommand>, CrearCompraValidator>();

        services.AddScoped<RecibirCompraHandler>();
        services.AddScoped<IValidator<RecibirCompraCommand>, RecibirCompraValidator>();

        services.AddScoped<ObtenerComprasHandler>();
        services.AddScoped<ObtenerCompraPorIdHandler>();

        // Stock
        services.AddScoped<RegistrarAjusteStockHandler>();
        services.AddScoped<IValidator<RegistrarAjusteStockCommand>, RegistrarAjusteStockValidator>();
        services.AddScoped<ObtenerMovimientosStockHandler>();
        services.AddScoped<ObtenerResumenStockHandler>();

        return services;
    }
}
