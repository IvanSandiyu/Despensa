namespace Despensa.Application.Productos.CambiarEstadoProducto;

public sealed record CambiarEstadoProductoCommand(Guid Id, bool Activo);
