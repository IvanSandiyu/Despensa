using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Proveedores;
using FluentValidation;

namespace Despensa.Application.Proveedores.CrearProveedor;

public sealed class CrearProveedorHandler
{
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CrearProveedorCommand> _validator;

    public CrearProveedorHandler(
        IProveedorRepository proveedorRepository,
        IUnitOfWork unitOfWork,
        IValidator<CrearProveedorCommand> validator)
    {
        _proveedorRepository = proveedorRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProveedorResponse> HandleAsync(
        CrearProveedorCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var nombreNormalizado = command.Nombre.Trim();
        if (await _proveedorRepository.ExisteNombreAsync(nombreNormalizado, null, cancellationToken))
        {
            throw new BusinessRuleException(
                "proveedor_nombre_duplicado",
                $"Ya existe un proveedor con el nombre '{nombreNormalizado}'.");
        }

        var proveedor = Proveedor.Crear(
            command.Nombre,
            command.Rubro,
            command.Contacto,
            command.Telefono);

        await _proveedorRepository.AgregarAsync(proveedor, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProveedorResponse.Desde(proveedor);
    }
}
