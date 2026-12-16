using Despensa.Domain.Ventas;

namespace Despensa.Application.Ventas.CrearVenta;

public sealed record CrearVentaLinea(Guid ProductoId, decimal Cantidad);

public sealed record CrearVentaCommand(
    string? Cliente,
    MedioPago MedioPago,
    List<CrearVentaLinea> Lineas,
    Guid? ClienteFiadoId = null);
