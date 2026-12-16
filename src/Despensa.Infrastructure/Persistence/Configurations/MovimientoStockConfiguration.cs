using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using Despensa.Domain.Stock;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class MovimientoStockConfiguration : IEntityTypeConfiguration<MovimientoStock>
{
    public void Configure(EntityTypeBuilder<MovimientoStock> builder)
    {
        builder.ToTable("MovimientosStock");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FechaUtc).IsRequired();
        builder.Property(x => x.ProductoId).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<int>().IsRequired();
        builder.Property(x => x.Cantidad).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.Motivo).HasMaxLength(MovimientoStock.MotivoMaxLength).IsRequired();
        builder.Property(x => x.VentaId);
        builder.Property(x => x.CompraId);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(x => x.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Venta>()
            .WithMany()
            .HasForeignKey(x => x.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Compra>()
            .WithMany()
            .HasForeignKey(x => x.CompraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FechaUtc);
        builder.HasIndex(x => x.ProductoId);
        builder.HasIndex(x => x.VentaId);
        builder.HasIndex(x => x.CompraId);
    }
}
