namespace Despensa.Application.Fiado.ActualizarClienteFiado;

public sealed record ActualizarClienteFiadoCommand(
    Guid Id,
    string Nombre,
    string? Telefono);
