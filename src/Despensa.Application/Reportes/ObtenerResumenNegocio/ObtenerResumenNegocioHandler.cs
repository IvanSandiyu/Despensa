using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;

namespace Despensa.Application.Reportes.ObtenerResumenNegocio;

public sealed class ObtenerResumenNegocioHandler
{
    private readonly IVentaRepository _ventaRepository;
    private readonly IProductoRepository _productoRepository;
    private readonly IClienteFiadoRepository _clienteFiadoRepository;

    public ObtenerResumenNegocioHandler(
        IVentaRepository ventaRepository,
        IProductoRepository productoRepository,
        IClienteFiadoRepository clienteFiadoRepository)
    {
        _ventaRepository = ventaRepository;
        _productoRepository = productoRepository;
        _clienteFiadoRepository = clienteFiadoRepository;
    }

    public async Task<ResumenNegocioResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;
        var inicioHoy = ahora.Date;
        var inicioSemana = inicioHoy.AddDays(-6);
        var inicioMes = new DateTime(ahora.Year, ahora.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var ventas = await _ventaRepository.ListarAsync(cancellationToken);
        var productos = await _productoRepository.ListarAsync(null, null, false, cancellationToken);
        var clientes = await _clienteFiadoRepository.ListarAsync(cancellationToken);

        var ventasCobradas = ventas.Where(venta => venta.Estado == EstadoVenta.Cobrada).ToList();
        var ventasHoy = ventasCobradas.Where(venta => venta.FechaUtc >= inicioHoy).ToList();
        var ventasSemana = ventasCobradas.Where(venta => venta.FechaUtc >= inicioSemana).ToList();
        var ventasMes = ventasCobradas.Where(venta => venta.FechaUtc >= inicioMes).ToList();

        var totalHoy = ventasHoy.Sum(venta => venta.Total);
        var totalSemana = ventasSemana.Sum(venta => venta.Total);
        var totalMes = ventasMes.Sum(venta => venta.Total);
        var totalHistorico = ventasCobradas.Sum(venta => venta.Total);

        var ventasResumen = new VentasResumenResponse(
            ventasHoy.Count,
            totalHoy,
            ventasHoy.Count == 0 ? 0m : decimal.Round(totalHoy / ventasHoy.Count, 2, MidpointRounding.AwayFromZero),
            ventasSemana.Count,
            totalSemana,
            ventasMes.Count,
            totalMes,
            totalHistorico,
            ventas.Count(venta => venta.Estado == EstadoVenta.Anulada));

        var productosActivos = productos.Where(producto => producto.Activo).ToList();
        var valorVenta = productosActivos.Sum(producto => producto.PrecioVenta * producto.StockActual);
        var valorCosto = productosActivos.Sum(producto => (producto.PrecioCosto ?? 0m) * producto.StockActual);

        var inventario = new InventarioResumenResponse(
            productosActivos.Count,
            productos.Count - productosActivos.Count,
            productosActivos.Count(producto => producto.StockActual <= producto.StockMinimo),
            productosActivos.Count(producto => producto.StockActual <= 0m),
            valorVenta,
            valorCosto,
            valorVenta - valorCosto);

        var fiado = new FiadoResumenResponse(
            clientes.Count(cliente => cliente.Activo),
            clientes.Count(cliente => cliente.Deuda > 0m),
            clientes.Sum(cliente => cliente.Deuda));

        var porMedioPago = ventasCobradas
            .GroupBy(venta => venta.MedioPago)
            .OrderByDescending(grupo => grupo.Sum(venta => venta.Total))
            .Select(grupo => new VentaMedioPagoResumenResponse(
                grupo.Key.ToString(),
                grupo.Count(),
                grupo.Sum(venta => venta.Total)))
            .ToList();

        var ventasPorDia = ventasCobradas
            .Where(venta => venta.FechaUtc >= inicioSemana)
            .GroupBy(venta => DateOnly.FromDateTime(venta.FechaUtc.Date))
            .ToDictionary(grupo => grupo.Key, grupo => grupo.ToList());

        var ultimos7Dias = Enumerable.Range(0, 7)
            .Select(offset => DateOnly.FromDateTime(inicioSemana.AddDays(offset)))
            .Select(fecha =>
            {
                ventasPorDia.TryGetValue(fecha, out var delDia);
                delDia ??= [];
                return new VentaDiariaResumenResponse(
                    fecha,
                    delDia.Count,
                    delDia.Sum(venta => venta.Total));
            })
            .ToList();

        var productosMasVendidos = ventasCobradas
            .SelectMany(venta => venta.Lineas)
            .GroupBy(linea => new { linea.ProductoId, linea.NombreProducto })
            .Select(grupo => new ProductoVendidoResumenResponse(
                grupo.Key.ProductoId,
                grupo.Key.NombreProducto,
                grupo.Sum(linea => linea.Cantidad),
                grupo.Sum(linea => linea.Subtotal)))
            .OrderByDescending(producto => producto.CantidadVendida)
            .ThenByDescending(producto => producto.TotalVendido)
            .Take(5)
            .ToList();

        var bajoStock = productosActivos
            .Where(producto => producto.StockActual <= producto.StockMinimo)
            .OrderBy(producto => producto.StockActual)
            .ThenBy(producto => producto.Nombre)
            .Take(8)
            .Select(producto => new ProductoBajoStockResumenResponse(
                producto.Id,
                producto.Nombre,
                producto.Categoria,
                producto.StockActual,
                producto.StockMinimo))
            .ToList();

        var ventasRecientes = ventas
            .OrderByDescending(venta => venta.FechaUtc)
            .ThenByDescending(venta => venta.Numero)
            .Take(8)
            .Select(venta => new VentaRecienteResumenResponse(
                venta.Id,
                $"V-{venta.Numero:D6}",
                venta.FechaUtc,
                venta.Cliente,
                venta.MedioPago.ToString(),
                venta.Estado.ToString(),
                venta.Total,
                venta.CantidadItems))
            .ToList();

        return new ResumenNegocioResponse(
            ahora,
            ventasResumen,
            inventario,
            fiado,
            porMedioPago,
            ultimos7Dias,
            productosMasVendidos,
            bajoStock,
            ventasRecientes);
    }
}
