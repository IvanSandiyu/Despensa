using FluentValidation;

namespace Despensa.Application.Fiado.CondonarDeudaFiado;

public sealed class CondonarDeudaFiadoValidator : AbstractValidator<CondonarDeudaFiadoCommand>
{
    public CondonarDeudaFiadoValidator()
    {
        RuleFor(x => x.ClienteFiadoId).NotEmpty().WithMessage("El cliente es obligatorio.");
    }
}
