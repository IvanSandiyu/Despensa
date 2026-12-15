namespace Despensa.Application.Autenticacion.IniciarSesion;

public sealed record IniciarSesionResponse(
    Guid UsuarioId,
    string Nombre,
    string Email,
    string Rol,
    string Token);
