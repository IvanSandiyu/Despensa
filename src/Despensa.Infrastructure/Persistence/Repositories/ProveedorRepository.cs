using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Proveedores;
using Microsoft.EntityFrameworkCore;

namespace Despensa.Infrastructure.Persistence.Repositories;

public sealed class ProveedorRepository : IProveedorRepository
{
    private readonly DespensaDbContext _dbContext;

    public ProveedorRepository(DespensaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Proveedor>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Proveedores
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<Proveedor?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Proveedores.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Proveedores
            .AsNoTracking()
            .Where(x => x.Nombre == nombre);

        if (excluirId.HasValue)
        {
            var idExcluido = excluirId.Value;
            query = query.Where(x => x.Id != idExcluido);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AgregarAsync(Proveedor proveedor, CancellationToken cancellationToken = default)
    {
        await _dbContext.Proveedores.AddAsync(proveedor, cancellationToken);
    }
}
