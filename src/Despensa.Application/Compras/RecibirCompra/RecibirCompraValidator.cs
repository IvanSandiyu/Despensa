using FluentValidation;

namespace Despensa.Application.Compras.RecibirCompra;

public sealed class RecibirCompraValidator : AbstractValidator<RecibirCompraCommand>
{
    public RecibirCompraValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador de la compra es obligatorio.");
    }
}
