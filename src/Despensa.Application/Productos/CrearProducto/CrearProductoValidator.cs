using Despensa.Domain.Productos;
using FluentValidation;

namespace Despensa.Application.Productos.CrearProducto;

public sealed class CrearProductoValidator : AbstractValidator<CrearProductoCommand>
{
    public CrearProductoValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del producto es obligatorio.")
            .Must(nombre => nombre is null || nombre.Trim().Length >= 2)
                .WithMessage("El nombre del producto debe tener al menos 2 caracteres.")
            .Must(nombre => nombre is null || nombre.Trim().Length <= Producto.NombreMaxLength)
                .WithMessage($"El nombre del producto no puede superar los {Producto.NombreMaxLength} caracteres.");

        RuleFor(x => x.CodigoBarras)
            .MaximumLength(Producto.CodigoBarrasMaxLength)
                .WithMessage($"El código de barras no puede superar los {Producto.CodigoBarrasMaxLength} caracteres.");

        RuleFor(x => x.Categoria)
            .NotEmpty().WithMessage("La categoría del producto es obligatoria.")
            .Must(categoria => categoria is null || categoria.Trim().Length <= Producto.CategoriaMaxLength)
                .WithMessage($"La categoría no puede superar los {Producto.CategoriaMaxLength} caracteres.");

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio de venta debe ser mayor a cero.")
            .LessThanOrEqualTo(Producto.PrecioMaximo)
                .WithMessage($"El precio de venta no puede superar los {Producto.PrecioMaximo:N2}.")
            .Must(precio => decimal.Round(precio, 2) == precio)
                .WithMessage("El precio de venta no puede tener más de 2 decimales.");

        RuleFor(x => x.TipoVenta)
            .IsInEnum().WithMessage("La forma de venta debe ser 'Unidad' o 'Peso'.");

        RuleFor(x => x.StockInicial)
            .GreaterThanOrEqualTo(0).WithMessage("El stock inicial no puede ser negativo.")
            .LessThanOrEqualTo(Producto.CantidadMaxima).WithMessage("El stock inicial supera el máximo permitido.")
            .Must(cantidad => decimal.Round(cantidad, 3) == cantidad)
                .WithMessage("El stock inicial no puede tener más de 3 decimales.");

        RuleFor(x => x.StockMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.")
            .LessThanOrEqualTo(Producto.CantidadMaxima).WithMessage("El stock mínimo supera el máximo permitido.")
            .Must(cantidad => decimal.Round(cantidad, 3) == cantidad)
                .WithMessage("El stock mínimo no puede tener más de 3 decimales.");

        RuleFor(x => x.PrecioCosto!.Value)
            .GreaterThanOrEqualTo(0).WithMessage("El precio de costo no puede ser negativo.")
            .LessThanOrEqualTo(Producto.PrecioMaximo)
                .WithMessage($"El precio de costo no puede superar los {Producto.PrecioMaximo:N2}.")
            .Must(costo => decimal.Round(costo, 2) == costo)
                .WithMessage("El precio de costo no puede tener más de 2 decimales.")
            .When(x => x.PrecioCosto.HasValue);

        RuleFor(x => x.ProveedorId!.Value)
            .NotEqual(Guid.Empty).WithMessage("El proveedor seleccionado no es válido.")
            .When(x => x.ProveedorId.HasValue);

        RuleFor(x => x.CodigoProveedor)
            .MaximumLength(Producto.CodigoProveedorMaxLength)
                .WithMessage($"El código de proveedor no puede superar los {Producto.CodigoProveedorMaxLength} caracteres.");

        RuleFor(x => x.UnidadesPorCaja!.Value)
            .InclusiveBetween(1, Producto.UnidadesPorCajaMaximas)
                .WithMessage($"Las unidades o gramos por caja deben estar entre 1 y {Producto.UnidadesPorCajaMaximas:N0}.")
            .When(x => x.UnidadesPorCaja.HasValue);

        RuleFor(x => x.GananciaPorcentaje!.Value)
            .InclusiveBetween(0, Producto.GananciaPorcentajeMaxima)
                .WithMessage($"El porcentaje de ganancia debe estar entre 0 y {Producto.GananciaPorcentajeMaxima:N0}.")
            .Must(ganancia => decimal.Round(ganancia, 2) == ganancia)
                .WithMessage("El porcentaje de ganancia no puede tener más de 2 decimales.")
            .When(x => x.GananciaPorcentaje.HasValue);
    }
}
