using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly DespensaDbContext _dbContext;

    public UsuarioRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Usuarios.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
    }

    public async Task AgregarAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        await _dbContext.Usuarios.AddAsync(usuario, cancellationToken);
    }
}
