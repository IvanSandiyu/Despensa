using Despensa.Application.Stock;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using FluentValidation;

namespace Despensa.Application.Stock.RegistrarAjusteStock;

public sealed record RegistrarAjusteStockCommand(
    Guid ProductoId,
    TipoAjusteStock Tipo,
    decimal Cantidad,
    string? Motivo = null);

public sealed class RegistrarAjusteStockValidator : AbstractValidator<RegistrarAjusteStockCommand>
{
    public RegistrarAjusteStockValidator()
    {
        RuleFor(x => x.ProductoId)
            .NotEmpty().WithMessage("Seleccioná un producto válido.");

        RuleFor(x => x.Tipo)
            .IsInEnum().WithMessage("El tipo debe ser Entrada, Salida, Merma o Conteo.");

        RuleFor(x => x.Cantidad)
            .LessThanOrEqualTo(Producto.CantidadMaxima)
                .WithMessage($"La cantidad no puede superar {Producto.CantidadMaxima:N3}.")
            .Must(cantidad => decimal.Round(cantidad, 3) == cantidad)
                .WithMessage("La cantidad no puede tener más de 3 decimales.");

        RuleFor(x => x.Cantidad)
            .GreaterThan(0m).WithMessage("La cantidad debe ser mayor a cero.")
            .When(x => x.Tipo != TipoAjusteStock.Conteo);

        RuleFor(x => x.Cantidad)
            .GreaterThanOrEqualTo(0m).WithMessage("El conteo no puede ser negativo.")
            .When(x => x.Tipo == TipoAjusteStock.Conteo);

        RuleFor(x => x.Motivo)
            .MaximumLength(MovimientoStock.MotivoMaxLength)
                .WithMessage($"El motivo no puede superar los {MovimientoStock.MotivoMaxLength} caracteres.");
    }
}
