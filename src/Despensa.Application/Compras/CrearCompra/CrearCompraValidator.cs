using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using FluentValidation;

namespace Despensa.Application.Compras.CrearCompra;

public sealed class CrearCompraValidator : AbstractValidator<CrearCompraCommand>
{
    public CrearCompraValidator()
    {
        RuleFor(x => x.ProveedorId)
            .NotEmpty().WithMessage("El proveedor de la compra es obligatorio.");

        RuleFor(x => x.Comprobante)
            .MaximumLength(Compra.ComprobanteMaxLength)
                .WithMessage($"El comprobante no puede superar los {Compra.ComprobanteMaxLength} caracteres.");

        RuleFor(x => x.Lineas)
            .NotEmpty().WithMessage("La compra debe incluir al menos un producto.");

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
                        context.AddFailure("Las líneas de la compra no pueden ser nulas.");
                        continue;
                    }

                    if (linea.ProductoId == Guid.Empty)
                    {
                        context.AddFailure("El producto de cada línea es obligatorio.");
                    }
                    else if (!productos.Add(linea.ProductoId))
                    {
                        context.AddFailure("No se puede repetir el mismo producto en la compra.");
                    }

                    if (linea.Cantidad <= 0)
                    {
                        context.AddFailure("La cantidad comprada debe ser mayor a cero.");
                    }
                    else
                    {
                        if (linea.Cantidad > Producto.CantidadMaxima)
                        {
                            context.AddFailure("La cantidad comprada supera el máximo permitido.");
                        }

                        if (decimal.Round(linea.Cantidad, 3) != linea.Cantidad)
                        {
                            context.AddFailure("La cantidad comprada no puede tener más de 3 decimales.");
                        }

                        if (linea.EsCaja && decimal.Truncate(linea.Cantidad) != linea.Cantidad)
                        {
                            context.AddFailure("La cantidad de cajas debe ser un número entero.");
                        }
                    }

                    if (linea.UnidadesPorCaja.HasValue &&
                        (linea.UnidadesPorCaja.Value <= 0 ||
                         linea.UnidadesPorCaja.Value > Producto.UnidadesPorCajaMaximas))
                    {
                        context.AddFailure(
                            $"Las unidades o gramos por caja deben estar entre 1 y {Producto.UnidadesPorCajaMaximas:N0}.");
                    }

                    if (linea.PrecioUnitario <= 0)
                    {
                        context.AddFailure("El precio unitario de compra debe ser mayor a cero.");
                    }
                    else
                    {
                        if (linea.PrecioUnitario > CompraLinea.PrecioUnitarioMaximo)
                        {
                            context.AddFailure(
                                $"El precio unitario de compra no puede superar los {CompraLinea.PrecioUnitarioMaximo:N2}.");
                        }

                        if (decimal.Round(linea.PrecioUnitario, 2) != linea.PrecioUnitario)
                        {
                            context.AddFailure("El precio unitario de compra no puede tener más de 2 decimales.");
                        }
                    }
                }
            });
    }
}
