using Despensa.Domain.Fiado;
using FluentValidation;

namespace Despensa.Application.Fiado.CrearClienteFiado;

public sealed class CrearClienteFiadoValidator : AbstractValidator<CrearClienteFiadoCommand>
{
    public CrearClienteFiadoValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del cliente es obligatorio.")
            .Must(nombre => nombre is null || nombre.Trim().Length <= ClienteFiado.NombreMaxLength)
                .WithMessage($"El nombre del cliente no puede superar los {ClienteFiado.NombreMaxLength} caracteres.");

        RuleFor(x => x.Telefono)
            .MaximumLength(ClienteFiado.TelefonoMaxLength)
                .WithMessage($"El teléfono del cliente no puede superar los {ClienteFiado.TelefonoMaxLength} caracteres.");
    }
}
