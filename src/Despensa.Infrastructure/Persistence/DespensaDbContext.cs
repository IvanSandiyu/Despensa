using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Caja;
using Despensa.Domain.Compras;
using Despensa.Domain.Fiado;
using Despensa.Domain.Productos;
using Despensa.Domain.Proveedores;
using Despensa.Domain.Stock;
using Despensa.Domain.Usuarios;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Despensa.Infrastructure.Persistence;

public sealed class DespensaDbContext : DbContext, IUnitOfWork
{
    public DespensaDbContext(DbContextOptions<DespensaDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<Producto> Productos => Set<Producto>();

    public DbSet<Venta> Ventas => Set<Venta>();

    public DbSet<MovimientoStock> MovimientosStock => Set<MovimientoStock>();

    public DbSet<MovimientoCaja> MovimientosCaja => Set<MovimientoCaja>();

    public DbSet<ClienteFiado> ClientesFiado => Set<ClienteFiado>();

    public DbSet<MovimientoFiado> MovimientosFiado => Set<MovimientoFiado>();

    public DbSet<Proveedor> Proveedores => Set<Proveedor>();

    public DbSet<Compra> Compras => Set<Compra>();

    public DbSet<CompraLinea> CompraLineas => Set<CompraLinea>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DespensaDbContext).Assembly);

        // SQL Server devuelve DateTime con Kind=Unspecified. Al materializar, marcamos las
        // fechas como UTC para que la API las serialice con sufijo Z y el front las convierta
        // correctamente a la hora local. No cambia el esquema ni requiere migración.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(new ValueConverter<DateTime, DateTime>(
                        valor => valor,
                        valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc)));
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(new ValueConverter<DateTime?, DateTime?>(
                        valor => valor,
                        valor => valor.HasValue
                            ? DateTime.SpecifyKind(valor.Value, DateTimeKind.Utc)
                            : valor));
                }
            }
        }
    }
}
