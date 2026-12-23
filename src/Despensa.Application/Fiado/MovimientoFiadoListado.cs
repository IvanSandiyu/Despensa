using Despensa.Domain.Fiado;

namespace Despensa.Application.Fiado;

public sealed record MovimientoFiadoListado(
    Guid Id,
    Guid ClienteFiadoId,
    string ClienteNombre,
    Guid? VentaId,
    TipoMovimientoFiado Tipo,
    decimal Monto,
    DateTime FechaUtc);
