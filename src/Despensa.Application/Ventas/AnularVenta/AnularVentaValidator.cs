using FluentValidation;

namespace Despensa.Application.Ventas.AnularVenta;

public sealed class AnularVentaValidator : AbstractValidator<AnularVentaCommand>
{
    public AnularVentaValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador de la venta es obligatorio.");
    }
}
