using Despensa.Domain.Common;

namespace Despensa.Domain.Fiado;

public sealed class MovimientoFiado
{
    public Guid Id { get; private set; }
    public DateTime FechaUtc { get; private set; }
    public Guid ClienteFiadoId { get; private set; }
    public Guid? VentaId { get; private set; }
    public TipoMovimientoFiado Tipo { get; private set; }
    public decimal Monto { get; private set; }

    private MovimientoFiado()
    {
    }

    public static MovimientoFiado Crear(
        Guid clienteFiadoId,
        TipoMovimientoFiado tipo,
        decimal monto,
        Guid? ventaId = null,
        DateTime? fechaUtc = null)
    {
        if (clienteFiadoId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "fiado_movimiento_invalido",
                "El cliente del movimiento fiado es obligatorio.");
        }

        if (!Enum.IsDefined(tipo))
        {
            throw new BusinessRuleException(
                "fiado_movimiento_invalido",
                "El tipo de movimiento fiado debe ser VentaFiada, Pago o AnulacionVenta.");
        }

        if (ventaId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "fiado_movimiento_invalido",
                "La venta asociada al movimiento fiado no es válida.");
        }

        if (monto <= 0)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto del movimiento fiado debe ser mayor a cero.");
        }

        if (monto > ClienteFiado.MontoMaximo)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto del movimiento fiado supera el máximo permitido.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            throw new BusinessRuleException(
                "fiado_monto_invalido",
                "El monto del movimiento fiado no puede tener más de 2 decimales.");
        }

        return new MovimientoFiado
        {
            Id = Guid.NewGuid(),
            FechaUtc = fechaUtc ?? DateTime.UtcNow,
            ClienteFiadoId = clienteFiadoId,
            VentaId = ventaId,
            Tipo = tipo,
            Monto = monto
        };
    }
}
