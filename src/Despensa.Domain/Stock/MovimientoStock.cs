using Despensa.Domain.Common;
using Despensa.Domain.Productos;

namespace Despensa.Domain.Stock;

public sealed class MovimientoStock
{
    public const int MotivoMaxLength = 200;

    public Guid Id { get; private set; }
    public DateTime FechaUtc { get; private set; }
    public Guid ProductoId { get; private set; }
    public TipoMovimientoStock Tipo { get; private set; }
    public decimal Cantidad { get; private set; }
    public string Motivo { get; private set; } = string.Empty;
    public Guid? VentaId { get; private set; }
    public Guid? CompraId { get; private set; }

    private MovimientoStock()
    {
    }

    public static MovimientoStock Crear(
        Guid productoId,
        TipoMovimientoStock tipo,
        decimal cantidad,
        string motivo,
        Guid? ventaId = null,
        DateTime? fechaUtc = null,
        Guid? compraId = null)
    {
        if (productoId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "stock_movimiento_invalido",
                "El producto del movimiento de stock es obligatorio.");
        }

        if (compraId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "stock_movimiento_invalido",
                "La compra asociada al movimiento de stock no es válida.");
        }

        if (ventaId.HasValue && compraId.HasValue)
        {
            throw new BusinessRuleException(
                "stock_movimiento_invalido",
                "Un movimiento de stock no puede estar asociado a una venta y a una compra a la vez.");
        }

        if (!Enum.IsDefined(tipo))
        {
            throw new BusinessRuleException(
                "stock_movimiento_invalido",
                "El tipo de movimiento de stock debe ser Entrada, Salida, Merma o Ajuste.");
        }

        // En un ajuste por conteo la cantidad guardada es el stock final y puede ser cero.
        var cantidadInvalida = tipo == TipoMovimientoStock.Ajuste ? cantidad < 0 : cantidad <= 0;
        if (cantidadInvalida)
        {
            throw new BusinessRuleException(
                "stock_cantidad_invalida",
                tipo == TipoMovimientoStock.Ajuste
                    ? "El stock final del ajuste no puede ser negativo."
                    : "La cantidad del movimiento de stock debe ser mayor a cero.");
        }

        if (cantidad > Producto.CantidadMaxima)
        {
            throw new BusinessRuleException(
                "stock_cantidad_invalida",
                "La cantidad del movimiento de stock supera el máximo permitido.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "stock_cantidad_invalida",
                "La cantidad del movimiento de stock no puede tener más de 3 decimales.");
        }

        var motivoNormalizado = (motivo ?? string.Empty).Trim();
        if (motivoNormalizado.Length == 0)
        {
            throw new BusinessRuleException(
                "stock_motivo_invalido",
                "El motivo del movimiento de stock es obligatorio.");
        }

        if (motivoNormalizado.Length > MotivoMaxLength)
        {
            throw new BusinessRuleException(
                "stock_motivo_invalido",
                $"El motivo del movimiento de stock no puede superar los {MotivoMaxLength} caracteres.");
        }

        return new MovimientoStock
        {
            Id = Guid.NewGuid(),
            FechaUtc = fechaUtc ?? DateTime.UtcNow,
            ProductoId = productoId,
            Tipo = tipo,
            Cantidad = cantidad,
            Motivo = motivoNormalizado,
            VentaId = ventaId,
            CompraId = compraId
        };
    }
}
