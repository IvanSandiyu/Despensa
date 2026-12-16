using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;
using FluentValidation;

namespace Despensa.Application.Ventas.CrearVenta;

public sealed class CrearVentaValidator : AbstractValidator<CrearVentaCommand>
{
    public CrearVentaValidator()
    {
        RuleFor(x => x.MedioPago)
            .IsInEnum().WithMessage("El medio de pago debe ser Efectivo, Tarjeta, Transferencia o Fiado.");

        RuleFor(x => x.Cliente)
            .MaximumLength(Venta.ClienteMaxLength)
                .WithMessage($"El nombre del cliente no puede superar los {Venta.ClienteMaxLength} caracteres.");

        RuleFor(x => x.ClienteFiadoId)
            .Must((command, clienteFiadoId) => command.MedioPago == MedioPago.Fiado || !clienteFiadoId.HasValue)
                .WithMessage("Solo las ventas fiadas pueden asociarse a una cuenta corriente.");

        RuleFor(x => x.Lineas)
            .NotEmpty().WithMessage("La venta debe incluir al menos un producto.");

        RuleFor(x => x.Lineas)
            .Custom((lineas, context) =>
            {
                if (lineas is null)
                {
                    return;
                }

                var productos = new HashSet<Guid>();

                foreach (var linea in lineas)
                {
                    if (linea is null)
                    {
                        context.AddFailure("Las líneas de la venta no pueden ser nulas.");
                        continue;
                    }

                    if (linea.ProductoId == Guid.Empty)
                    {
                        context.AddFailure("El producto de cada línea es obligatorio.");
                    }
                    else if (!productos.Add(linea.ProductoId))
                    {
                        context.AddFailure("No se puede repetir el mismo producto en la venta.");
                    }

                    if (linea.Cantidad <= 0)
                    {
                        context.AddFailure("La cantidad vendida debe ser mayor a cero.");
                        continue;
                    }

                    if (linea.Cantidad > Producto.CantidadMaxima)
                    {
                        context.AddFailure("La cantidad vendida supera el máximo permitido.");
                    }

                    if (decimal.Round(linea.Cantidad, 3) != linea.Cantidad)
                    {
                        context.AddFailure("La cantidad vendida no puede tener más de 3 decimales.");
                    }
                }
            });
    }
}
