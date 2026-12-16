using Despensa.Domain.Fiado;

namespace Despensa.Application.Fiado;

public sealed record ClienteFiadoResponse(
    Guid Id,
    string Nombre,
    string? Telefono,
    decimal Deuda,
    bool Activo,
    DateTime FechaCreacionUtc,
    DateTime FechaActualizacionUtc)
{
    public static ClienteFiadoResponse Desde(ClienteFiado cliente)
    {
        return new ClienteFiadoResponse(
            cliente.Id,
            cliente.Nombre,
            cliente.Telefono,
            cliente.Deuda,
            cliente.Activo,
            cliente.FechaCreacionUtc,
            cliente.FechaActualizacionUtc);
    }
}
