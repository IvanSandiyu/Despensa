namespace Despensa.Application.Common;

public sealed record PaginaResultado<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Pagina,
    int TamanoPagina,
    int TotalPaginas);
