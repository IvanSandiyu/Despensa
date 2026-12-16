using Despensa.Domain.Fiado;
using FluentValidation;

namespace Despensa.Application.Fiado.ActualizarClienteFiado;

public sealed class ActualizarClienteFiadoValidator : AbstractValidator<ActualizarClienteFiadoCommand>
{
    public ActualizarClienteFiadoValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador del cliente es obligatorio.");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del cliente es obligatorio.")
            .Must(nombre => nombre is null || nombre.Trim().Length <= ClienteFiado.NombreMaxLength)
                .WithMessage($"El nombre del cliente no puede superar los {ClienteFiado.NombreMaxLength} caracteres.");

        RuleFor(x => x.Telefono)
            .MaximumLength(ClienteFiado.TelefonoMaxLength)
                .WithMessage($"El teléfono del cliente no puede superar los {ClienteFiado.TelefonoMaxLength} caracteres.");
    }
}
