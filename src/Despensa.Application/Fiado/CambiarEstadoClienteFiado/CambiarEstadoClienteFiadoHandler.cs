using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Fiado.CambiarEstadoClienteFiado;

public sealed class CambiarEstadoClienteFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CambiarEstadoClienteFiadoCommand> _validator;

    public CambiarEstadoClienteFiadoHandler(
        IClienteFiadoRepository clienteFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CambiarEstadoClienteFiadoCommand> validator)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ClienteFiadoResponse> HandleAsync(
        CambiarEstadoClienteFiadoCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var cliente = await _clienteFiadoRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("ClienteFiado", command.Id);

        if (command.Activo)
        {
            cliente.Activar();
        }
        else
        {
            cliente.Desactivar();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ClienteFiadoResponse.Desde(cliente);
    }
}
