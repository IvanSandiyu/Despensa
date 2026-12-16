using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using FluentValidation;

namespace Despensa.Application.Fiado.RegistrarPagoFiado;

public sealed class RegistrarPagoFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository;
    private readonly IMovimientoCajaRepository _movimientoCajaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegistrarPagoFiadoCommand> _validator;

    public RegistrarPagoFiadoHandler(
        IClienteFiadoRepository clienteFiadoRepository,
        IMovimientoFiadoRepository movimientoFiadoRepository,
        IMovimientoCajaRepository movimientoCajaRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegistrarPagoFiadoCommand> validator)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
        _movimientoFiadoRepository = movimientoFiadoRepository;
        _movimientoCajaRepository = movimientoCajaRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PagoFiadoResponse> HandleAsync(
        RegistrarPagoFiadoCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var cliente = await _clienteFiadoRepository.ObtenerPorIdAsync(command.ClienteFiadoId, cancellationToken)
            ?? throw new NotFoundException("ClienteFiado", command.ClienteFiadoId);

        var fecha = DateTime.UtcNow;
        cliente.RegistrarPago(command.Monto, fecha);

        var movimiento = MovimientoFiado.Crear(
            cliente.Id,
            TipoMovimientoFiado.Pago,
            command.Monto,
            fechaUtc: fecha);
        await _movimientoFiadoRepository.AgregarAsync(movimiento, cancellationToken);

        // El cobro de la cuenta corriente ingresa a caja con el medio de cobro elegido.
        await _movimientoCajaRepository.AgregarAsync(
            MovimientoCaja.Crear(
                null,
                TipoMovimientoCaja.Ingreso,
                command.MedioPago,
                command.Monto,
                $"Cobro de fiado - {cliente.Nombre}",
                fecha),
            cancellationToken);

        // El pago (deuda + movimiento fiado + ingreso de caja) se guarda en un único SaveChanges.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PagoFiadoResponse(
            ClienteFiadoResponse.Desde(cliente),
            MovimientoFiadoResponse.Desde(movimiento, cliente.Nombre));
    }
}
