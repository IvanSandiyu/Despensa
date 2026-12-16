using Despensa.Domain.Fiado;
using Despensa.Domain.Ventas;
using FluentValidation;

namespace Despensa.Application.Fiado.RegistrarPagoFiado;

public sealed class RegistrarPagoFiadoValidator : AbstractValidator<RegistrarPagoFiadoCommand>
{
    public RegistrarPagoFiadoValidator()
    {
        RuleFor(x => x.ClienteFiadoId)
            .NotEmpty().WithMessage("El cliente del pago es obligatorio.");

        RuleFor(x => x.Monto)
            .GreaterThan(0).WithMessage("El monto del pago debe ser mayor a cero.")
            .LessThanOrEqualTo(ClienteFiado.MontoMaximo)
                .WithMessage("El monto del pago supera el máximo permitido.")
            .Must(monto => decimal.Round(monto, 2) == monto)
                .WithMessage("El monto del pago no puede tener más de 2 decimales.");

        RuleFor(x => x.MedioPago)
            .IsInEnum().WithMessage("El medio de cobro no es válido.")
            .NotEqual(MedioPago.Fiado)
                .WithMessage("El cobro de fiado debe registrarse en Efectivo, Tarjeta o Transferencia.");
    }
}
