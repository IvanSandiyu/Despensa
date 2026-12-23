using Despensa.Application.Common.Interfaces;
using Despensa.Application.Stock;
using Despensa.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class MovimientoStockRepository : IMovimientoStockRepository
{
    private readonly DespensaDbContext _dbContext;

    public MovimientoStockRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AgregarAsync(MovimientoStock movimiento, CancellationToken cancellationToken = default)
    {
        await _dbContext.MovimientosStock.AddAsync(movimiento, cancellationToken);
    }

    public async Task<IReadOnlyList<MovimientoStockListado>> ListarAsync(
        string? busqueda,
        TipoMovimientoStock? tipo,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var termino = busqueda?.Trim();
        var tieneTermino = !string.IsNullOrWhiteSpace(termino);

        var filas = await (
                from movimiento in _dbContext.MovimientosStock.AsNoTracking()
                join producto in _dbContext.Productos.AsNoTracking()
                    on movimiento.ProductoId equals producto.Id
                where !tieneTermino ||
                    producto.Nombre.Contains(termino!) ||
                    movimiento.Motivo.Contains(termino!)
                where !tipo.HasValue || movimiento.Tipo == tipo.Value
                orderby movimiento.FechaUtc descending, movimiento.Id descending
                select new
                {
                    movimiento.Id,
                    movimiento.FechaUtc,
                    movimiento.ProductoId,
                    Producto = producto.Nombre,
                    movimiento.Tipo,
                    movimiento.Cantidad,
                    movimiento.Motivo,
                    movimiento.VentaId,
                    movimiento.CompraId
                })
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return filas
            .Select(fila => new MovimientoStockListado(
                fila.Id,
                fila.FechaUtc,
                fila.ProductoId,
                fila.Producto,
                fila.Tipo,
                fila.Cantidad,
                fila.Motivo,
                fila.VentaId,
                fila.CompraId))
            .ToList();
    }

    public async Task<int> ContarAsync(
        string? busqueda,
        TipoMovimientoStock? tipo,
        CancellationToken cancellationToken = default)
    {
        var termino = busqueda?.Trim();
        var tieneTermino = !string.IsNullOrWhiteSpace(termino);

        return await (
                from movimiento in _dbContext.MovimientosStock.AsNoTracking()
                join producto in _dbContext.Productos.AsNoTracking()
                    on movimiento.ProductoId equals producto.Id
                where !tieneTermino ||
                    producto.Nombre.Contains(termino!) ||
                    movimiento.Motivo.Contains(termino!)
                where !tipo.HasValue || movimiento.Tipo == tipo.Value
                select movimiento.Id)
            .CountAsync(cancellationToken);
    }

    public async Task<ResumenStockHoy> ObtenerResumenHoyAsync(
        DateTime inicioHoyUtc,
        DateTime finHoyUtc,
        CancellationToken cancellationToken = default)
    {
        var resumen = await _dbContext.MovimientosStock
            .AsNoTracking()
            .Where(x => x.FechaUtc >= inicioHoyUtc && x.FechaUtc < finHoyUtc)
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                Movimientos = grupo.Count(),
                Entradas = grupo.Sum(x =>
                    x.Tipo == TipoMovimientoStock.Entrada ? x.Cantidad : 0m),
                Salidas = grupo.Sum(x =>
                    x.Tipo == TipoMovimientoStock.Salida || x.Tipo == TipoMovimientoStock.Merma
                        ? x.Cantidad
                        : 0m)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return resumen is null
            ? new ResumenStockHoy(0, 0m, 0m)
            : new ResumenStockHoy(resumen.Movimientos, resumen.Entradas, resumen.Salidas);
    }
}
