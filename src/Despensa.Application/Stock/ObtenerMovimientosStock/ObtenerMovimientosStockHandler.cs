using Despensa.Application.Common;
using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Common;
using Despensa.Domain.Stock;

namespace Despensa.Application.Stock.ObtenerMovimientosStock;

public sealed record ObtenerMovimientosStockQuery(
    string? Busqueda = null,
    string? Tipo = null,
    int Pagina = 1,
    int TamanoPagina = 25);

public sealed class ObtenerMovimientosStockHandler
{
    private const int TamanoPaginaMaximo = 100;

    private readonly IMovimientoStockRepository _movimientoStockRepository;

    public ObtenerMovimientosStockHandler(IMovimientoStockRepository movimientoStockRepository)
    {
        _movimientoStockRepository = movimientoStockRepository;
    }

    public async Task<PaginaResultado<MovimientoStockResponse>> HandleAsync(
        ObtenerMovimientosStockQuery query,
        CancellationToken cancellationToken = default)
    {
        var busqueda = string.IsNullOrWhiteSpace(query.Busqueda) ? null : query.Busqueda.Trim();
        TipoMovimientoStock? tipo = null;

        if (!string.IsNullOrWhiteSpace(query.Tipo) &&
            !string.Equals(query.Tipo.Trim(), "Todos", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<TipoAjusteStock>(query.Tipo.Trim(), ignoreCase: true, out var tipoAjuste) ||
                !Enum.IsDefined(tipoAjuste))
            {
                throw new BusinessRuleException(
                    "stock_tipo_invalido",
                    "El tipo de movimiento debe ser Entrada, Salida, Merma o Conteo.");
            }

            tipo = tipoAjuste switch
            {
                TipoAjusteStock.Entrada => TipoMovimientoStock.Entrada,
                TipoAjusteStock.Salida => TipoMovimientoStock.Salida,
                TipoAjusteStock.Merma => TipoMovimientoStock.Merma,
                TipoAjusteStock.Conteo => TipoMovimientoStock.Ajuste,
                _ => null
            };
        }

        var pagina = query.Pagina < 1 ? 1 : query.Pagina;
        var tamanoPagina = query.TamanoPagina < 1
            ? 25
            : Math.Min(query.TamanoPagina, TamanoPaginaMaximo);

        var items = await _movimientoStockRepository.ListarAsync(
            busqueda,
            tipo,
            pagina,
            tamanoPagina,
            cancellationToken);
        var total = await _movimientoStockRepository.ContarAsync(busqueda, tipo, cancellationToken);

        var respuesta = items
            .Select(item => MovimientoStockResponse.Desde(
                item.Id,
                item.FechaUtc,
                item.ProductoId,
                item.Producto,
                item.Tipo,
                item.Cantidad,
                item.Motivo,
                item.VentaId,
                item.CompraId))
            .ToList();

        var totalPaginas = total == 0
            ? 1
            : (int)Math.Ceiling(total / (double)tamanoPagina);

        return new PaginaResultado<MovimientoStockResponse>(
            respuesta,
            total,
            pagina,
            tamanoPagina,
            totalPaginas);
    }
}
