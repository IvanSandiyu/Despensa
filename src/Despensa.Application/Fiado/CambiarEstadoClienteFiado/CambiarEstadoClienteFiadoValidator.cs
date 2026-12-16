using FluentValidation;

namespace Despensa.Application.Fiado.CambiarEstadoClienteFiado;

public sealed class CambiarEstadoClienteFiadoValidator : AbstractValidator<CambiarEstadoClienteFiadoCommand>
{
    public CambiarEstadoClienteFiadoValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador del cliente es obligatorio.");
    }
}
