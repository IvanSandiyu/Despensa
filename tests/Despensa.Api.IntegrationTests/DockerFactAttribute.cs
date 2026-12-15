namespace Despensa.Api.IntegrationTests;

internal static class DockerDisponible
{
    public static bool EstaDisponible { get; } = Detectar();

    private static bool Detectar()
    {
        var dockerHost = Environment.GetEnvironmentVariable("DOCKER_HOST");
        if (!string.IsNullOrWhiteSpace(dockerHost))
        {
            return true;
        }

        if (OperatingSystem.IsWindows())
        {
            return File.Exists(@"\\.\pipe\docker_engine") ||
                   File.Exists(@"\\.\pipe\dockerDesktopLinuxEngine");
        }

        return File.Exists("/var/run/docker.sock");
    }
}

/// <summary>
/// Los tests de integración necesitan Docker para levantar SQL Server con Testcontainers.
/// Si Docker no está disponible, se marcan como omitidos en lugar de fallar.
/// </summary>
public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (!DockerDisponible.EstaDisponible)
        {
            Skip = "Requiere Docker activo para levantar SQL Server con Testcontainers.";
        }
    }
}
