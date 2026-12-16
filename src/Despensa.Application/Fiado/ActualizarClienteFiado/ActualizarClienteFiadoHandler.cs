using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Fiado.ActualizarClienteFiado;

public sealed class ActualizarClienteFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ActualizarClienteFiadoCommand> _validator;

    public ActualizarClienteFiadoHandler(
        IClienteFiadoRepository clienteFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<ActualizarClienteFiadoCommand> validator)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ClienteFiadoResponse> HandleAsync(
        ActualizarClienteFiadoCommand command,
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

        var nombreNormalizado = command.Nombre.Trim();
        if (await _clienteFiadoRepository.ExisteNombreAsync(nombreNormalizado, cliente.Id, cancellationToken))
        {
            throw new BusinessRuleException(
                "fiado_nombre_duplicado",
                $"Ya existe otro cliente de fiado con el nombre '{nombreNormalizado}'.");
        }

        cliente.Actualizar(command.Nombre, command.Telefono);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ClienteFiadoResponse.Desde(cliente);
    }
}
