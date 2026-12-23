namespace Despensa.Application.Common;

/// <summary>
/// El negocio opera en Argentina (UTC-3). Las fechas de la base se guardan en UTC,
/// pero los días ("hoy", "semana", "mes") deben cortarse a las 00:00 hora local.
/// </summary>
public static class TiempoArgentina
{
    private static readonly TimeZoneInfo Zona = ResolverZona();

    public static DateTime AObtenerHoraLocal(DateTime utc)
    {
        var normalizada = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(normalizada, Zona);
    }

    public static DateOnly AObtenerFechaLocal(DateTime utc)
    {
        return DateOnly.FromDateTime(AObtenerHoraLocal(utc));
    }

    public static DateTime AObtenerUtc(DateOnly fechaLocal)
    {
        var local = fechaLocal.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, Zona);
    }

    public static DateTime InicioDelDiaUtc(DateOnly fechaLocal)
    {
        return AObtenerUtc(fechaLocal);
    }

    public static DateTime FinDelDiaUtc(DateOnly fechaLocal)
    {
        return AObtenerUtc(fechaLocal.AddDays(1));
    }

    private static TimeZoneInfo ResolverZona()
    {
        foreach (var id in new[] { "America/Argentina/Buenos_Aires", "Argentina Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        // Argentina no aplica horario de verano actualmente: respaldo fijo UTC-3.
        return TimeZoneInfo.CreateCustomTimeZone(
            "Argentina",
            TimeSpan.FromHours(-3),
            "Argentina",
            "Argentina");
    }
}
