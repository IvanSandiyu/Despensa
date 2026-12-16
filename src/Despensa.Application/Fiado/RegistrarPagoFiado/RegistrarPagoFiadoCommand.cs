using Despensa.Domain.Ventas;

namespace Despensa.Application.Fiado.RegistrarPagoFiado;

public sealed record RegistrarPagoFiadoCommand(
    Guid ClienteFiadoId,
    decimal Monto,
    MedioPago MedioPago);
