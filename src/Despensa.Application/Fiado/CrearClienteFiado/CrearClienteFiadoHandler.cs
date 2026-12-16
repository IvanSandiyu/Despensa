using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Fiado;
using FluentValidation;

namespace Despensa.Application.Fiado.CrearClienteFiado;

public sealed class CrearClienteFiadoHandler
{
    private readonly IClienteFiadoRepository _clienteFiadoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearClienteFiadoCommand> _validator;

    public CrearClienteFiadoHandler(
        IClienteFiadoRepository clienteFiadoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearClienteFiadoCommand> validator)
    {
        _clienteFiadoRepository = clienteFiadoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ClienteFiadoResponse> HandleAsync(
        CrearClienteFiadoCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var nombreNormalizado = command.Nombre.Trim();
        if (await _clienteFiadoRepository.ExisteNombreAsync(nombreNormalizado, null, cancellationToken))
        {
            throw new BusinessRuleException(
                "fiado_nombre_duplicado",
                $"Ya existe un cliente de fiado con el nombre '{nombreNormalizado}'.");
        }

        var cliente = ClienteFiado.Crear(command.Nombre, command.Telefono);

        await _clienteFiadoRepository.AgregarAsync(cliente, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ClienteFiadoResponse.Desde(cliente);
    }
}
