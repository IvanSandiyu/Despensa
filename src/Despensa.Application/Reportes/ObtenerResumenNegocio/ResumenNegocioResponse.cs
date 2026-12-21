namespace Despensa.Application.Reportes.ObtenerResumenNegocio;

public sealed record ResumenNegocioResponse(
    DateTime GeneradoUtc,
    VentasResumenResponse Ventas,
    InventarioResumenResponse Inventario,
    FiadoResumenResponse Fiado,
    IReadOnlyList<VentaMedioPagoResumenResponse> VentasPorMedioPago,
    IReadOnlyList<VentaDiariaResumenResponse> VentasUltimos7Dias,
    IReadOnlyList<ProductoVendidoResumenResponse> ProductosMasVendidos,
    IReadOnlyList<ProductoBajoStockResumenResponse> ProductosBajoStock,
    IReadOnlyList<VentaRecienteResumenResponse> VentasRecientes);

public sealed record VentasResumenResponse(
    int CantidadHoy,
    decimal TotalHoy,
    decimal TicketPromedioHoy,
    int CantidadSemana,
    decimal TotalSemana,
    int CantidadMes,
    decimal TotalMes,
    decimal TotalHistorico,
    int VentasAnuladas);

public sealed record InventarioResumenResponse(
    int ProductosActivos,
    int ProductosInactivos,
    int ProductosBajoStock,
    int ProductosSinStock,
    decimal ValorVentaInventario,
    decimal ValorCostoInventario,
    decimal GananciaPotencialInventario);

public sealed record FiadoResumenResponse(
    int ClientesActivos,
    int ClientesConDeuda,
    decimal DeudaTotal);

public sealed record VentaMedioPagoResumenResponse(
    string MedioPago,
    int Cantidad,
    decimal Total);

public sealed record VentaDiariaResumenResponse(
    DateOnly Fecha,
    int Cantidad,
    decimal Total);

public sealed record ProductoVendidoResumenResponse(
    Guid ProductoId,
    string Nombre,
    decimal CantidadVendida,
    decimal TotalVendido);

public sealed record ProductoBajoStockResumenResponse(
    Guid ProductoId,
    string Nombre,
    string Categoria,
    decimal StockActual,
    decimal StockMinimo);

public sealed record VentaRecienteResumenResponse(
    Guid Id,
    string NumeroComprobante,
    DateTime FechaUtc,
    string Cliente,
    string MedioPago,
    string Estado,
    decimal Total,
    decimal CantidadItems);