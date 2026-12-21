using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;

namespace Despensa.Application.Compras;

internal static class RecepcionCompra
{
    public static async Task RecibirAsync(
        Compra compra,
        IReadOnlyDictionary<Guid, Producto> productosPorId,
        IMovimientoStockRepository movimientoStockRepository,
        DateTime? fechaUtc,
        CancellationToken cancellationToken)
    {
        // Validar que todos los productos existan antes de tocar el stock.
        foreach (var linea in compra.Lineas)
        {
            if (!productosPorId.ContainsKey(linea.ProductoId))
            {
                throw new BusinessRuleException(
                    "compra_producto_no_encontrado",
                    $"El producto con identificador '{linea.ProductoId}' no existe; no se puede recibir la compra.");
            }
        }

        var fecha = fechaUtc ?? DateTime.UtcNow;
        compra.Recibir(fecha);

        foreach (var linea in compra.Lineas)
        {
            productosPorId[linea.ProductoId].ReponerStock(linea.CantidadEnUnidades);
        }

        foreach (var linea in compra.Lineas)
        {
            await movimientoStockRepository.AgregarAsync(
                MovimientoStock.Crear(
                    linea.ProductoId,
                    TipoMovimientoStock.Entrada,
                    linea.CantidadEnUnidades,
                    "Recepción de compra",
                    fechaUtc: fecha,
                    compraId: compra.Id),
                cancellationToken);
        }
    }
}
