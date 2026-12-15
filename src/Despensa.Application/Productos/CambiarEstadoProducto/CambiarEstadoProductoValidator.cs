using FluentValidation;

namespace Despensa.Application.Productos.CambiarEstadoProducto;

public sealed class CambiarEstadoProductoValidator : AbstractValidator<CambiarEstadoProductoCommand>
{
    public CambiarEstadoProductoValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador del producto es obligatorio.");
    }
}
