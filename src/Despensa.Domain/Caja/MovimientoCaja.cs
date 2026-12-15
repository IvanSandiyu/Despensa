using Despensa.Domain.Common;
using Despensa.Domain.Ventas;

namespace Despensa.Domain.Caja;

public sealed class MovimientoCaja
{
    public const int ConceptoMaxLength = 200;
    public const decimal MontoMaximo = 99_999_999_999_999.99m;

    public Guid Id { get; private set; }
    public DateTime FechaUtc { get; private set; }
    public Guid VentaId { get; private set; }
    public TipoMovimientoCaja Tipo { get; private set; }
    public MedioPago MedioPago { get; private set; }
    public decimal Monto { get; private set; }
    public string Concepto { get; private set; } = string.Empty;

    private MovimientoCaja()
    {
    }

    public static MovimientoCaja Crear(
        Guid ventaId,
        TipoMovimientoCaja tipo,
        MedioPago medioPago,
        decimal monto,
        string concepto,
        DateTime? fechaUtc = null)
    {
        if (ventaId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "caja_movimiento_invalido",
                "La venta asociada al movimiento de caja es obligatoria.");
        }

        if (!Enum.IsDefined(tipo))
        {
            throw new BusinessRuleException(
                "caja_movimiento_invalido",
                "El tipo de movimiento de caja debe ser Ingreso o Egreso.");
        }

        if (!Enum.IsDefined(medioPago))
        {
            throw new BusinessRuleException(
                "caja_movimiento_invalido",
                "El medio de pago del movimiento de caja no es válido.");
        }

        if (monto <= 0)
        {
            throw new BusinessRuleException(
                "caja_monto_invalido",
                "El monto del movimiento de caja debe ser mayor a cero.");
        }

        if (monto > MontoMaximo)
        {
            throw new BusinessRuleException(
                "caja_monto_invalido",
                "El monto del movimiento de caja supera el máximo permitido.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            throw new BusinessRuleException(
                "caja_monto_invalido",
                "El monto del movimiento de caja no puede tener más de 2 decimales.");
        }

        var conceptoNormalizado = (concepto ?? string.Empty).Trim();
        if (conceptoNormalizado.Length == 0)
        {
            throw new BusinessRuleException(
                "caja_concepto_invalido",
                "El concepto del movimiento de caja es obligatorio.");
        }

        if (conceptoNormalizado.Length > ConceptoMaxLength)
        {
            throw new BusinessRuleException(
                "caja_concepto_invalido",
                $"El concepto del movimiento de caja no puede superar los {ConceptoMaxLength} caracteres.");
        }

        return new MovimientoCaja
        {
            Id = Guid.NewGuid(),
            FechaUtc = fechaUtc ?? DateTime.UtcNow,
            VentaId = ventaId,
            Tipo = tipo,
            MedioPago = medioPago,
            Monto = monto,
            Concepto = conceptoNormalizado
        };
    }
}
