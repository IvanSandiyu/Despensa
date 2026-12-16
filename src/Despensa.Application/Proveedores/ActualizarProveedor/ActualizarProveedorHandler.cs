using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Proveedores.ActualizarProveedor;

public sealed class ActualizarProveedorHandler
{
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ActualizarProveedorCommand> _validator;

    public ActualizarProveedorHandler(
        IProveedorRepository proveedorRepository,
        IUnitOfWork unitOfWork,
        IValidator<ActualizarProveedorCommand> validator)
    {
        _proveedorRepository = proveedorRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProveedorResponse> HandleAsync(
        ActualizarProveedorCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var proveedor = await _proveedorRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Proveedor", command.Id);

        var nombreNormalizado = command.Nombre.Trim();
        if (await _proveedorRepository.ExisteNombreAsync(nombreNormalizado, proveedor.Id, cancellationToken))
        {
            throw new BusinessRuleException(
                "proveedor_nombre_duplicado",
                $"Ya existe otro proveedor con el nombre '{nombreNormalizado}'.");
        }

        proveedor.Actualizar(command.Nombre, command.Rubro, command.Contacto, command.Telefono);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProveedorResponse.Desde(proveedor);
    }
}
