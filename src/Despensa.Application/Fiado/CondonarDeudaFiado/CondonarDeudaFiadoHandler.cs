using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using FluentValidation;

namespace Despensa.Application.Fiado.CondonarDeudaFiado;

public sealed class CondonarDeudaFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IMovimientoFiadoRepository _movimientoFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CondonarDeudaFiadoCommand> _validator;

    public CondonarDeudaFiadoHandler(
        IClienteFiadoRepository clienteFiadoRepository,
        IMovimientoFiadoRepository movimientoFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CondonarDeudaFiadoCommand> validator)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
        _movimientoFiadoRepository = movimientoFiadoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PagoFiadoResponse> HandleAsync(
        CondonarDeudaFiadoCommand command,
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
        var monto = cliente.CondonarDeuda(fecha);

        var movimiento = MovimientoFiado.Crear(
            cliente.Id,
            TipoMovimientoFiado.Condonacion,
            monto,
            fechaUtc: fecha);
        await _movimientoFiadoRepository.AgregarAsync(movimiento, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PagoFiadoResponse(
            ClienteFiadoResponse.Desde(cliente),
            MovimientoFiadoResponse.Desde(movimiento, cliente.Nombre));
    }
}
