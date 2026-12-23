using Despensa.Application.Common.Interfaces;
using Despensa.Application.Reportes.ObtenerResumenNegocio;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class ResumenNegocioRepository : IResumenNegocioRepository
{
    // Argentina continental no aplica horario de verano: UTC-3 todo el año.
    // Se usa esta constante solo para agrupar fechas locales dentro de SQL Server.
    private const int HorasOffsetArgentina = -3;

    private readonly DespensaDbContext _dbContext;

    public ResumenNegocioRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<VentasResumenResponse> ObtenerVentasAsync(
        DateTime inicioHoyUtc,
        DateTime finHoyUtc,
        DateTime inicioSemanaUtc,
        DateTime inicioMesUtc,
        CancellationToken cancellationToken = default)
    {
        var datos = await _dbContext.Ventas
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                CantidadHoy = grupo.Count(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioHoyUtc &&
                    venta.FechaUtc < finHoyUtc),
                TotalHoy = grupo.Sum(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioHoyUtc &&
                    venta.FechaUtc < finHoyUtc
                        ? venta.Total
                        : 0m),
                CantidadSemana = grupo.Count(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioSemanaUtc &&
                    venta.FechaUtc < finHoyUtc),
                TotalSemana = grupo.Sum(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioSemanaUtc &&
                    venta.FechaUtc < finHoyUtc
                        ? venta.Total
                        : 0m),
                CantidadMes = grupo.Count(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioMesUtc &&
                    venta.FechaUtc < finHoyUtc),
                TotalMes = grupo.Sum(venta =>
                    venta.Estado == EstadoVenta.Cobrada &&
                    venta.FechaUtc >= inicioMesUtc &&
                    venta.FechaUtc < finHoyUtc
                        ? venta.Total
                        : 0m),
                TotalHistorico = grupo.Sum(venta =>
                    venta.Estado == EstadoVenta.Cobrada ? venta.Total : 0m),
                VentasAnuladas = grupo.Count(venta => venta.Estado == EstadoVenta.Anulada)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (datos is null)
        {
            return new VentasResumenResponse(0, 0m, 0m, 0, 0m, 0, 0m, 0m, 0);
        }

        var ticketPromedioHoy = datos.CantidadHoy == 0
            ? 0m
            : decimal.Round(datos.TotalHoy / datos.CantidadHoy, 2, MidpointRounding.AwayFromZero);

        return new VentasResumenResponse(
            datos.CantidadHoy,
            datos.TotalHoy,
            ticketPromedioHoy,
            datos.CantidadSemana,
            datos.TotalSemana,
            datos.CantidadMes,
            datos.TotalMes,
            datos.TotalHistorico,
            datos.VentasAnuladas);
    }

    public async Task<InventarioResumenResponse> ObtenerInventarioAsync(
        CancellationToken cancellationToken = default)
    {
        var datos = await _dbContext.Productos
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                ProductosActivos = grupo.Count(producto => producto.Activo),
                ProductosInactivos = grupo.Count(producto => !producto.Activo),
                ProductosBajoStock = grupo.Count(producto =>
                    producto.Activo && producto.StockActual <= producto.StockMinimo),
                ProductosSinStock = grupo.Count(producto =>
                    producto.Activo && producto.StockActual <= 0m),
                ValorVenta = grupo.Sum(producto =>
                    producto.Activo ? producto.PrecioVenta * producto.StockActual : 0m),
                ValorCosto = grupo.Sum(producto =>
                    producto.Activo
                        ? (producto.PrecioCosto ?? 0m) * producto.StockActual
                        : 0m)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (datos is null)
        {
            return new InventarioResumenResponse(0, 0, 0, 0, 0m, 0m, 0m);
        }

        return new InventarioResumenResponse(
            datos.ProductosActivos,
            datos.ProductosInactivos,
            datos.ProductosBajoStock,
            datos.ProductosSinStock,
            datos.ValorVenta,
            datos.ValorCosto,
            datos.ValorVenta - datos.ValorCosto);
    }

    public async Task<FiadoResumenResponse> ObtenerFiadoAsync(
        CancellationToken cancellationToken = default)
    {
        var datos = await _dbContext.ClientesFiado
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                ClientesActivos = grupo.Count(cliente => cliente.Activo),
                ClientesConDeuda = grupo.Count(cliente => cliente.Deuda > 0m),
                DeudaTotal = grupo.Sum(cliente => cliente.Deuda)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return datos is null
            ? new FiadoResumenResponse(0, 0, 0m)
            : new FiadoResumenResponse(datos.ClientesActivos, datos.ClientesConDeuda, datos.DeudaTotal);
    }

    public async Task<IReadOnlyList<VentaMedioPagoResumenResponse>> ObtenerVentasPorMedioPagoAsync(
        CancellationToken cancellationToken = default)
    {
        var filas = await _dbContext.Ventas
            .AsNoTracking()
            .Where(venta => venta.Estado == EstadoVenta.Cobrada)
            .GroupBy(venta => venta.MedioPago)
            .Select(grupo => new
            {
                MedioPago = grupo.Key,
                Cantidad = grupo.Count(),
                Total = grupo.Sum(venta => venta.Total)
            })
            .ToListAsync(cancellationToken);

        return filas
            .OrderByDescending(fila => fila.Total)
            .ThenBy(fila => fila.MedioPago.ToString())
            .Select(fila => new VentaMedioPagoResumenResponse(
                fila.MedioPago.ToString(),
                fila.Cantidad,
                fila.Total))
            .ToList();
    }

    public async Task<IReadOnlyList<VentaDiariaResumenResponse>> ObtenerVentasDiariasAsync(
        DateTime inicioSemanaUtc,
        DateTime finHoyUtc,
        CancellationToken cancellationToken = default)
    {
        var filas = await _dbContext.Ventas
            .AsNoTracking()
            .Where(venta =>
                venta.Estado == EstadoVenta.Cobrada &&
                venta.FechaUtc >= inicioSemanaUtc &&
                venta.FechaUtc < finHoyUtc)
            .GroupBy(venta => venta.FechaUtc.AddHours(HorasOffsetArgentina).Date)
            .Select(grupo => new
            {
                Fecha = grupo.Key,
                Cantidad = grupo.Count(),
                Total = grupo.Sum(venta => venta.Total)
            })
            .ToListAsync(cancellationToken);

        return filas
            .Select(fila => new VentaDiariaResumenResponse(
                DateOnly.FromDateTime(fila.Fecha),
                fila.Cantidad,
                fila.Total))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductoVendidoResumenResponse>> ObtenerProductosMasVendidosAsync(
        int cantidad,
        CancellationToken cancellationToken = default)
    {
        var filas = await (
                from linea in _dbContext.Set<VentaLinea>().AsNoTracking()
                join venta in _dbContext.Ventas.AsNoTracking() on linea.VentaId equals venta.Id
                where venta.Estado == EstadoVenta.Cobrada
                group linea by new { linea.ProductoId, linea.NombreProducto } into grupo
                orderby grupo.Sum(linea => linea.Cantidad) descending,
                    grupo.Sum(linea => linea.Subtotal) descending
                select new
                {
                    grupo.Key.ProductoId,
                    grupo.Key.NombreProducto,
                    CantidadVendida = grupo.Sum(linea => linea.Cantidad),
                    TotalVendido = grupo.Sum(linea => linea.Subtotal)
                })
            .Take(cantidad)
            .ToListAsync(cancellationToken);

        return filas
            .Select(fila => new ProductoVendidoResumenResponse(
                fila.ProductoId,
                fila.NombreProducto,
                fila.CantidadVendida,
                fila.TotalVendido))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductoBajoStockResumenResponse>> ObtenerProductosBajoStockAsync(
        int cantidad,
        CancellationToken cancellationToken = default)
    {
        var filas = await _dbContext.Productos
            .AsNoTracking()
            .Where(producto => producto.Activo && producto.StockActual <= producto.StockMinimo)
            .OrderBy(producto => producto.StockActual)
            .ThenBy(producto => producto.Nombre)
            .Take(cantidad)
            .Select(producto => new
            {
                producto.Id,
                producto.Nombre,
                producto.Categoria,
                producto.StockActual,
                producto.StockMinimo
            })
            .ToListAsync(cancellationToken);

        return filas
            .Select(fila => new ProductoBajoStockResumenResponse(
                fila.Id,
                fila.Nombre,
                fila.Categoria,
                fila.StockActual,
                fila.StockMinimo))
            .ToList();
    }

    public async Task<IReadOnlyList<VentaRecienteResumenResponse>> ObtenerVentasRecientesAsync(
        int cantidad,
        CancellationToken cancellationToken = default)
    {
        var filas = await _dbContext.Ventas
            .AsNoTracking()
            .OrderByDescending(venta => venta.FechaUtc)
            .ThenByDescending(venta => venta.Numero)
            .Take(cantidad)
            .Select(venta => new
            {
                venta.Id,
                venta.Numero,
                venta.FechaUtc,
                venta.Cliente,
                venta.MedioPago,
                venta.Estado,
                venta.Total,
                venta.CantidadItems
            })
            .ToListAsync(cancellationToken);

        return filas
            .Select(fila => new VentaRecienteResumenResponse(
                fila.Id,
                $"V-{fila.Numero:D6}",
                fila.FechaUtc,
                fila.Cliente,
                fila.MedioPago.ToString(),
                fila.Estado.ToString(),
                fila.Total,
                fila.CantidadItems))
            .ToList();
    }
}
