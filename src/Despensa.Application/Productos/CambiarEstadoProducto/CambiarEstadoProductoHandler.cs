using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using FluentValidation;

namespace Despensa.Application.Productos.CambiarEstadoProducto;

public sealed class CambiarEstadoProductoHandler
{
    private readonly IProductoRepository _productoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CambiarEstadoProductoCommand> _validator;

    public CambiarEstadoProductoHandler(
        IProductoRepository productoRepository,
        IUnitOfWork unitOfWork,
        IValidator<CambiarEstadoProductoCommand> validator)
    {
        _productoRepository = productoRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ProductoResponse> HandleAsync(CambiarEstadoProductoCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var producto = await _productoRepository.ObtenerPorIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Producto", command.Id);

        if (command.Activo)
        {
            producto.Activar();
        }
        else
        {
            producto.Desactivar();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductoResponse.Desde(producto);
    }
}
