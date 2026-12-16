using Despensa.Domain.Fiado;

namespace Despensa.Application.Fiado;

public sealed record MovimientoFiadoResponse(
    Guid Id,
    Guid ClienteFiadoId,
    string ClienteNombre,
    Guid? VentaId,
    TipoMovimientoFiado Tipo,
    decimal Monto,
    DateTime FechaUtc)
{
    public static MovimientoFiadoResponse Desde(MovimientoFiado movimiento, string clienteNombre)
    {
        return new MovimientoFiadoResponse(
            movimiento.Id,
            movimiento.ClienteFiadoId,
            clienteNombre,
            movimiento.VentaId,
            movimiento.Tipo,
            movimiento.Monto,
            movimiento.FechaUtc);
    }
}

public sealed record PagoFiadoResponse(
    ClienteFiadoResponse Cliente,
    MovimientoFiadoResponse Movimiento);
