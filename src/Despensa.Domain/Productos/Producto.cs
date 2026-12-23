using Despensa.Domain.Common;
using Despensa.Domain.Proveedores;

namespace Despensa.Domain.Productos;

public sealed class Producto
{
    public const int NombreMaxLength = 120;
    public const int CodigoBarrasMaxLength = 40;
    public const int CategoriaMaxLength = 60;
    public const int CodigoProveedorMaxLength = 40;
    public const decimal PrecioMaximo = 99_999_999.99m;
    public const decimal CantidadMaxima = 999_999_999.999m;
    public const int UnidadesPorCajaMaximas = 100_000;
    public const decimal GananciaPorcentajeMaxima = 10_000m;

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string? CodigoBarras { get; private set; }
    public Guid? ProveedorId { get; private set; }
    public Proveedor? Proveedor { get; private set; }
    public decimal? PrecioCosto { get; private set; }
    public string? CodigoProveedor { get; private set; }
    public int? UnidadesPorCaja { get; private set; }
    public decimal? GananciaPorcentaje { get; private set; }
    public string Categoria { get; private set; } = string.Empty;
    public decimal PrecioVenta { get; private set; }
    public TipoVenta TipoVenta { get; private set; }
    public decimal StockActual { get; private set; }
    public decimal StockMinimo { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime FechaActualizacionUtc { get; private set; }

    private Producto()
    {
    }

    public static Producto Crear(
        string nombre,
        string? codigoBarras,
        string categoria,
        decimal precioVenta,
        TipoVenta tipoVenta,
        decimal stockInicial,
        decimal stockMinimo,
        decimal? precioCosto = null,
        Guid? proveedorId = null,
        string? codigoProveedor = null,
        int? unidadesPorCaja = null,
        decimal? gananciaPorcentaje = null)
    {
        var ahora = DateTime.UtcNow;

        var producto = new Producto
        {
            Id = Guid.NewGuid(),
            Activo = true,
            FechaCreacionUtc = ahora,
            FechaActualizacionUtc = ahora
        };

        producto.DefinirDatos(nombre, codigoBarras, categoria, precioVenta, tipoVenta, stockMinimo);
        producto.DefinirProveedorYPrecioCosto(precioCosto, proveedorId, codigoProveedor);
        producto.DefinirUnidadesPorCaja(unidadesPorCaja);
        producto.DefinirGananciaPorcentaje(gananciaPorcentaje);
        producto.StockActual = ValidarCantidad(stockInicial, "El stock inicial");

        return producto;
    }

    /// <summary>
    /// Actualiza los datos del catálogo. El stock no se toca: se modifica únicamente
    /// a través de movimientos de stock.
    /// </summary>
    public void Actualizar(
        string nombre,
        string? codigoBarras,
        string categoria,
        decimal precioVenta,
        TipoVenta tipoVenta,
        decimal stockMinimo,
        decimal? precioCosto = null,
        Guid? proveedorId = null,
        string? codigoProveedor = null,
        int? unidadesPorCaja = null,
        decimal? gananciaPorcentaje = null)
    {
        DefinirDatos(nombre, codigoBarras, categoria, precioVenta, tipoVenta, stockMinimo);
        DefinirProveedorYPrecioCosto(precioCosto, proveedorId, codigoProveedor);
        DefinirUnidadesPorCaja(unidadesPorCaja);
        DefinirGananciaPorcentaje(gananciaPorcentaje);
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    private void DefinirProveedorYPrecioCosto(decimal? precioCosto, Guid? proveedorId, string? codigoProveedor)
    {
        if (precioCosto.HasValue)
        {
            if (precioCosto.Value < 0 || precioCosto.Value > PrecioMaximo)
            {
                throw new BusinessRuleException(
                    "producto_precio_costo_invalido",
                    "El precio de costo debe estar entre cero y el m\u00e1ximo permitido.");
            }

            if (decimal.Round(precioCosto.Value, 2) != precioCosto.Value)
            {
                throw new BusinessRuleException(
                    "producto_precio_costo_invalido",
                    "El precio de costo no puede tener m\u00e1s de 2 decimales.");
            }
        }

        if (proveedorId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "producto_proveedor_invalido",
                "El proveedor seleccionado no es v\u00e1lido.");
        }

        var codigoNormalizado = (codigoProveedor ?? string.Empty).Trim();
        if (codigoNormalizado.Length == 0)
        {
            codigoNormalizado = null;
        }

        if (codigoNormalizado is not null && codigoNormalizado.Length > CodigoProveedorMaxLength)
        {
            throw new BusinessRuleException(
                "producto_codigo_proveedor_invalido",
                $"El c\u00f3digo de proveedor no puede superar los {CodigoProveedorMaxLength} caracteres.");
        }

        PrecioCosto = precioCosto;
        ProveedorId = proveedorId;
        CodigoProveedor = codigoNormalizado;
    }

    private void DefinirUnidadesPorCaja(int? unidadesPorCaja)
    {
        if (unidadesPorCaja.HasValue && TipoVenta != TipoVenta.Unidad)
        {
            throw new BusinessRuleException(
                "producto_unidades_por_caja_invalido",
                "Las unidades por caja solo aplican a productos que se venden por unidad.");
        }

        if (unidadesPorCaja.HasValue &&
            (unidadesPorCaja.Value <= 0 || unidadesPorCaja.Value > UnidadesPorCajaMaximas))
        {
            throw new BusinessRuleException(
                "producto_unidades_por_caja_invalido",
                $"Las unidades por caja deben estar entre 1 y {UnidadesPorCajaMaximas:N0}.");
        }

        UnidadesPorCaja = unidadesPorCaja;
    }

    private void DefinirGananciaPorcentaje(decimal? gananciaPorcentaje)
    {
        if (gananciaPorcentaje.HasValue)
        {
            if (gananciaPorcentaje.Value < 0 || gananciaPorcentaje.Value > GananciaPorcentajeMaxima)
            {
                throw new BusinessRuleException(
                    "producto_ganancia_invalida",
                    $"El porcentaje de ganancia debe estar entre 0 y {GananciaPorcentajeMaxima:N0}.");
            }

            if (decimal.Round(gananciaPorcentaje.Value, 2) != gananciaPorcentaje.Value)
            {
                throw new BusinessRuleException(
                    "producto_ganancia_invalida",
                    "El porcentaje de ganancia no puede tener más de 2 decimales.");
            }
        }

        GananciaPorcentaje = gananciaPorcentaje;
    }

    /// <summary>
    /// Margen actual del producto. Si no se guardó un porcentaje explícito, se deduce
    /// del precio de costo y del precio de venta.
    /// </summary>
    public decimal? CalcularMargen()
    {
        if (GananciaPorcentaje.HasValue)
        {
            return GananciaPorcentaje;
        }

        if (PrecioCosto is null or <= 0)
        {
            return null;
        }

        return Math.Round(
            (PrecioVenta - PrecioCosto.Value) / PrecioCosto.Value * 100m,
            2,
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Actualiza el costo unitario y, si se conoce el margen, el precio de venta al público.
    /// Se usa al registrar compras por caja, donde el costo real es el precio de la caja
    /// dividido por las unidades que trae.
    /// </summary>
    public void ActualizarPreciosPorCompra(
        decimal costoUnitario,
        decimal? gananciaPorcentaje,
        int? unidadesPorCaja = null)
    {
        if (unidadesPorCaja.HasValue)
        {
            DefinirUnidadesPorCaja(unidadesPorCaja);
        }

        if (costoUnitario < 0 || costoUnitario > PrecioMaximo)
        {
            throw new BusinessRuleException(
                "producto_precio_costo_invalido",
                "El costo unitario calculado está fuera del rango permitido.");
        }

        var costo = Math.Round(costoUnitario, 2, MidpointRounding.AwayFromZero);
        PrecioCosto = costo;

        if (gananciaPorcentaje.HasValue)
        {
            DefinirGananciaPorcentaje(gananciaPorcentaje);

            var precio = Math.Round(
                costo * (1 + gananciaPorcentaje.Value / 100m),
                2,
                MidpointRounding.AwayFromZero);

            if (precio <= 0)
            {
                throw new BusinessRuleException(
                    "producto_precio_invalido",
                    "El precio de venta calculado debe ser mayor a cero.");
            }

            if (precio > PrecioMaximo)
            {
                throw new BusinessRuleException(
                    "producto_precio_invalido",
                    $"El precio de venta calculado no puede superar los {PrecioMaximo:N2}.");
            }

            PrecioVenta = precio;
        }

        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Activar()
    {
        Activo = true;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void Desactivar()
    {
        Activo = false;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Descuenta stock por una salida (por ejemplo, una venta). El stock solo cambia
    /// a través de operaciones como esta, que en la aplicación se acompañan con un movimiento.
    /// </summary>
    public void DescontarStock(decimal cantidad)
    {
        if (cantidad <= 0)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "La cantidad a descontar debe ser mayor a cero.");
        }

        if (cantidad > CantidadMaxima)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "La cantidad a descontar supera el máximo permitido.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "La cantidad a descontar no puede tener más de 3 decimales.");
        }

        if (cantidad > StockActual)
        {
            throw new BusinessRuleException(
                "producto_stock_insuficiente",
                $"No hay stock suficiente de '{Nombre}'. Disponible: {StockActual:0.###}, solicitado: {cantidad:0.###}.");
        }

        StockActual -= cantidad;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Fija el stock al valor contado físicamente (conteo de inventario).
    /// Se acompaña con un movimiento de ajuste.
    /// </summary>
    public void AjustarStock(decimal nuevoStock)
    {
        StockActual = ValidarCantidad(nuevoStock, "El stock ajustado");
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Repone stock (por ejemplo, al anular una venta). Se acompaña con un movimiento de entrada.
    /// </summary>
    public void ReponerStock(decimal cantidad)
    {
        if (cantidad <= 0)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "La cantidad a reponer debe ser mayor a cero.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "La cantidad a reponer no puede tener más de 3 decimales.");
        }

        if (StockActual + cantidad > CantidadMaxima)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                "El stock resultante supera el máximo permitido.");
        }

        StockActual += cantidad;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    private void DefinirDatos(
        string nombre,
        string? codigoBarras,
        string categoria,
        decimal precioVenta,
        TipoVenta tipoVenta,
        decimal stockMinimo)
    {
        var nombreNormalizado = (nombre ?? string.Empty).Trim();
        if (nombreNormalizado.Length < 2)
        {
            throw new BusinessRuleException(
                "producto_nombre_invalido",
                "El nombre del producto debe tener al menos 2 caracteres.");
        }

        if (nombreNormalizado.Length > NombreMaxLength)
        {
            throw new BusinessRuleException(
                "producto_nombre_invalido",
                $"El nombre del producto no puede superar los {NombreMaxLength} caracteres.");
        }

        var codigoNormalizado = (codigoBarras ?? string.Empty).Trim();
        if (codigoNormalizado.Length == 0)
        {
            codigoNormalizado = null;
        }

        if (codigoNormalizado is not null && codigoNormalizado.Length > CodigoBarrasMaxLength)
        {
            throw new BusinessRuleException(
                "producto_codigo_barras_invalido",
                $"El código de barras no puede superar los {CodigoBarrasMaxLength} caracteres.");
        }

        var categoriaNormalizada = (categoria ?? string.Empty).Trim();
        if (categoriaNormalizada.Length == 0)
        {
            throw new BusinessRuleException(
                "producto_categoria_invalida",
                "La categoría del producto es obligatoria.");
        }

        if (categoriaNormalizada.Length > CategoriaMaxLength)
        {
            throw new BusinessRuleException(
                "producto_categoria_invalida",
                $"La categoría no puede superar los {CategoriaMaxLength} caracteres.");
        }

        if (precioVenta <= 0)
        {
            throw new BusinessRuleException(
                "producto_precio_invalido",
                "El precio de venta debe ser mayor a cero.");
        }

        if (precioVenta > PrecioMaximo)
        {
            throw new BusinessRuleException(
                "producto_precio_invalido",
                $"El precio de venta no puede superar los {PrecioMaximo:N2}.");
        }

        if (decimal.Round(precioVenta, 2) != precioVenta)
        {
            throw new BusinessRuleException(
                "producto_precio_invalido",
                "El precio de venta no puede tener más de 2 decimales.");
        }

        if (!Enum.IsDefined(tipoVenta))
        {
            throw new BusinessRuleException(
                "producto_tipo_venta_invalido",
                "La forma de venta debe ser 'Unidad' o 'Peso'.");
        }

        Nombre = nombreNormalizado;
        CodigoBarras = codigoNormalizado;
        Categoria = categoriaNormalizada;
        PrecioVenta = precioVenta;
        TipoVenta = tipoVenta;
        StockMinimo = ValidarCantidad(stockMinimo, "El stock mínimo");
    }

    private static decimal ValidarCantidad(decimal cantidad, string descripcion)
    {
        if (cantidad < 0)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                $"{descripcion} no puede ser negativo.");
        }

        if (cantidad > CantidadMaxima)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                $"{descripcion} supera el máximo permitido.");
        }

        if (decimal.Round(cantidad, 3) != cantidad)
        {
            throw new BusinessRuleException(
                "producto_cantidad_invalida",
                $"{descripcion} no puede tener más de 3 decimales.");
        }

        return cantidad;
    }
}
