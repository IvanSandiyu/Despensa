using Despensa.Domain.Proveedores;
using FluentValidation;

namespace Despensa.Application.Proveedores.ActualizarProveedor;

public sealed class ActualizarProveedorValidator : AbstractValidator<ActualizarProveedorCommand>
{
    public ActualizarProveedorValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador del proveedor es obligatorio.");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del proveedor es obligatorio.")
            .Must(nombre => nombre is null || nombre.Trim().Length >= 2)
                .WithMessage("El nombre del proveedor debe tener al menos 2 caracteres.")
            .Must(nombre => nombre is null || nombre.Trim().Length <= Proveedor.NombreMaxLength)
                .WithMessage($"El nombre del proveedor no puede superar los {Proveedor.NombreMaxLength} caracteres.");

        RuleFor(x => x.Rubro)
            .MaximumLength(Proveedor.RubroMaxLength)
                .WithMessage($"El rubro no puede superar los {Proveedor.RubroMaxLength} caracteres.");

        RuleFor(x => x.Contacto)
            .MaximumLength(Proveedor.ContactoMaxLength)
                .WithMessage($"El contacto no puede superar los {Proveedor.ContactoMaxLength} caracteres.");

        RuleFor(x => x.Telefono)
            .MaximumLength(Proveedor.TelefonoMaxLength)
                .WithMessage($"El teléfono no puede superar los {Proveedor.TelefonoMaxLength} caracteres.");
    }
}
