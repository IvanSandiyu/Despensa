namespace Despensa.Domain.Usuarios;

public sealed class Usuario
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public RolUsuario Rol { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }

    private Usuario() { }

    public Usuario(Guid id, string nombre, string email, string passwordHash, RolUsuario rol)
    {
        Id = id;
        Nombre = nombre;
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Rol = rol;
        Activo = true;
        FechaCreacionUtc = DateTime.UtcNow;
    }

    public void ActualizarPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
    }
}
