using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Fiado;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class ClienteFiadoRepository : IClienteFiadoRepository
{
    private readonly DespensaDbContext _dbContext;

    public ClienteFiadoRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ClienteFiado>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ClientesFiado
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClienteFiado>> ListarPaginadoAsync(
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ClientesFiado
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .ThenBy(x => x.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> ContarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ClientesFiado.AsNoTracking().CountAsync(cancellationToken);
    }

    public async Task<ClienteFiado?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ClientesFiado.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ClientesFiado
            .AsNoTracking()
            .Where(x => x.Nombre == nombre);

        if (excluirId.HasValue)
        {
            var idExcluido = excluirId.Value;
            query = query.Where(x => x.Id != idExcluido);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AgregarAsync(ClienteFiado cliente, CancellationToken cancellationToken = default)
    {
        await _dbContext.ClientesFiado.AddAsync(cliente, cancellationToken);
    }
}
