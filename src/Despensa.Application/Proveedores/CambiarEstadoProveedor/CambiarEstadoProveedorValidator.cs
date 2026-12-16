using FluentValidation;

namespace Despensa.Application.Proveedores.CambiarEstadoProveedor;

public sealed class CambiarEstadoProveedorValidator : AbstractValidator<CambiarEstadoProveedorCommand>
{
    public CambiarEstadoProveedorValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador del proveedor es obligatorio.");
    }
}
