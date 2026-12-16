using Despensa.Domain.Fiado;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Numero).UseIdentityColumn();
        builder.Property(x => x.FechaUtc).IsRequired();
        builder.Property(x => x.Cliente).HasMaxLength(Venta.ClienteMaxLength).IsRequired();
        builder.Property(x => x.ClienteFiadoId);
        builder.Property(x => x.MedioPago).HasConversion<int>().IsRequired();
        builder.Property(x => x.Estado).HasConversion<int>().IsRequired();
        builder.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.CantidadItems).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.FechaAnulacionUtc);

        builder.HasMany(x => x.Lineas)
            .WithOne()
            .HasForeignKey(x => x.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ClienteFiado>()
            .WithMany()
            .HasForeignKey(x => x.ClienteFiadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Numero).IsUnique();
        builder.HasIndex(x => x.FechaUtc);
        builder.HasIndex(x => x.Estado);
        builder.HasIndex(x => x.ClienteFiadoId);
    }
}
