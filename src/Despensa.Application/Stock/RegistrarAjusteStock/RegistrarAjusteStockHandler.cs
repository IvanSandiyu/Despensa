using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using FluentValidation;

namespace Despensa.Application.Stock.RegistrarAjusteStock;

public sealed class RegistrarAjusteStockHandler
{
    private readonly IProductoRepository _productoRepository;
    private readonly IMovimientoStockRepository _movimientoStockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegistrarAjusteStockCommand> _validator;

    public RegistrarAjusteStockHandler(
        IProductoRepository productoRepository,
        IMovimientoStockRepository movimientoStockRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegistrarAjusteStockCommand> validator)
    {
        _productoRepository = productoRepository;
        _movimientoStockRepository = movimientoStockRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<MovimientoStockResponse> HandleAsync(
        RegistrarAjusteStockCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage));
            throw new BusinessRuleException("validation_error", errors);
        }

        var producto = await _productoRepository.ObtenerPorIdAsync(command.ProductoId, cancellationToken)
            ?? throw new NotFoundException("Producto", command.ProductoId);

        if (!producto.Activo)
        {
            throw new BusinessRuleException(
                "stock_producto_inactivo",
                $"El producto '{producto.Nombre}' est\u00e1 inactivo. Activalo desde Productos para mover su stock.");
        }

        var tipoMovimiento = command.Tipo switch
        {
            TipoAjusteStock.Entrada => TipoMovimientoStock.Entrada,
            TipoAjusteStock.Salida => TipoMovimientoStock.Salida,
            TipoAjusteStock.Merma => TipoMovimientoStock.Merma,
            TipoAjusteStock.Conteo => TipoMovimientoStock.Ajuste,
            _ => throw new BusinessRuleException(
                "stock_movimiento_invalido",
                "El tipo debe ser Entrada, Salida, Merma o Conteo.")
        };

        switch (command.Tipo)
        {
            case TipoAjusteStock.Entrada:
                producto.ReponerStock(command.Cantidad);
                break;
            case TipoAjusteStock.Salida:
                producto.DescontarStock(command.Cantidad);
                break;
            case TipoAjusteStock.Merma:
                producto.DescontarStock(command.Cantidad);
                break;
            case TipoAjusteStock.Conteo:
                producto.AjustarStock(command.Cantidad);
                break;
        }

        var motivo = (command.Motivo ?? string.Empty).Trim();
        if (motivo.Length == 0)
        {
            motivo = command.Tipo switch
            {
                TipoAjusteStock.Entrada => "Entrada manual de stock",
                TipoAjusteStock.Salida => "Salida manual de stock",
                TipoAjusteStock.Merma => "Merma de stock",
                TipoAjusteStock.Conteo => "Conteo físico de stock",
                _ => "Ajuste de stock"
            };
        }

        var movimiento = MovimientoStock.Crear(
            producto.Id,
            tipoMovimiento,
            command.Cantidad,
            motivo);

        await _movimientoStockRepository.AgregarAsync(movimiento, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MovimientoStockResponse.Desde(
            movimiento.Id,
            movimiento.FechaUtc,
            producto.Id,
            producto.Nombre,
            movimiento.Tipo,
            movimiento.Cantidad,
            movimiento.Motivo,
            movimiento.VentaId,
            movimiento.CompraId);
    }
}
