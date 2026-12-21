using System.Globalization;
using System.Text;

namespace Despensa.Application.Productos.Excel;

public static class ProductoExcelNormalizacion
{
    public static string LimpiarNombre(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(valor.Length);
        var ultimoEspacio = false;

        foreach (var caracter in valor)
        {
            if (char.IsControl(caracter))
            {
                continue;
            }

            if (char.IsWhiteSpace(caracter))
            {
                if (!ultimoEspacio && builder.Length > 0)
                {
                    builder.Append(' ');
                    ultimoEspacio = true;
                }

                continue;
            }

            builder.Append(caracter);
            ultimoEspacio = false;
        }

        return builder.ToString().Trim();
    }

    public static string NormalizarNombre(string? valor)
    {
        var limpio = LimpiarNombre(valor);
        if (limpio.Length == 0)
        {
            return string.Empty;
        }

        var descompuesto = limpio.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.ToLowerInvariant(caracter));
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string NormalizarHeader(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var descompuesto = valor.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (caracter is 'º' or '°')
            {
                builder.Append('o');
                continue;
            }

            if (caracter == 'ª')
            {
                builder.Append('a');
                continue;
            }

            if (char.IsLetterOrDigit(caracter))
            {
                builder.Append(char.ToLowerInvariant(caracter));
            }
        }

        return builder.ToString();
    }

    public static bool TryParseDecimal(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpio = texto.Trim()
            .Replace("$", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("\u00A0", string.Empty, StringComparison.Ordinal);

        if (limpio.Length == 0)
        {
            return false;
        }

        var tienePunto = limpio.Contains('.');
        var tieneComa = limpio.Contains(',');

        if (tienePunto && tieneComa)
        {
            if (limpio.LastIndexOf(',') > limpio.LastIndexOf('.'))
            {
                limpio = limpio.Replace(".", string.Empty, StringComparison.Ordinal)
                    .Replace(',', '.');
            }
            else
            {
                limpio = limpio.Replace(",", string.Empty, StringComparison.Ordinal);
            }
        }
        else if (tieneComa)
        {
            limpio = limpio.Replace(',', '.');
        }

        return decimal.TryParse(
            limpio,
            NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out valor);
    }
}
