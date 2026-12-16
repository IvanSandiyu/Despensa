using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Proveedores.CambiarEstadoProveedor;

public sealed class CambiarEstadoProveedorHandler
{
    private readonly IProveedorRepository _proveedorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CambiarEstadoProveedorCommand> _validator;

    public CambiarEstadoProveedorHandler(
        IProveedorRepository proveedorRepository,
        IUnitOfWork unitOfWork,
        IValidator<CambiarEstadoProveedorCommand> validator)
    {
        _proveedorRepository = proveedorRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProveedorResponse> HandleAsync(
        CambiarEstadoProveedorCommand command,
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

        if (command.Activo)
        {
            proveedor.Activar();
        }
        else
        {
            proveedor.Desactivar();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProveedorResponse.Desde(proveedor);
    }
}
