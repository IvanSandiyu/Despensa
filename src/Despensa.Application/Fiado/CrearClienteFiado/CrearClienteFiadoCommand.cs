namespace Despensa.Application.Fiado.CrearClienteFiado;

public sealed record CrearClienteFiadoCommand(
    string Nombre,
    string? Telefono);
