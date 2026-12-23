namespace Despensa.Application.Common;

public static class Paginacion
{
    public const int TamanoPaginaPorDefecto = 25;
    public const int TamanoPaginaMaximo = 100;

    public static (int Pagina, int TamanoPagina) Normalizar(int? pagina, int? tamanoPagina)
    {
        var paginaNormalizada = pagina.GetValueOrDefault(1);
        if (paginaNormalizada < 1)
        {
            paginaNormalizada = 1;
        }

        var tamanoNormalizado = tamanoPagina.GetValueOrDefault(TamanoPaginaPorDefecto);
        if (tamanoNormalizado < 1)
        {
            tamanoNormalizado = TamanoPaginaPorDefecto;
        }
        else if (tamanoNormalizado > TamanoPaginaMaximo)
        {
            tamanoNormalizado = TamanoPaginaMaximo;
        }

        return (paginaNormalizada, tamanoNormalizado);
    }

    public static PaginaResultado<T> CrearResultado<T>(
        IReadOnlyList<T> items,
        int total,
        int pagina,
        int tamanoPagina)
    {
        var totalPaginas = total == 0
            ? 1
            : (int)Math.Ceiling(total / (double)tamanoPagina);

        return new PaginaResultado<T>(items, total, pagina, tamanoPagina, totalPaginas);
    }
}
