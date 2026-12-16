using Despensa.Domain.Fiado;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class MovimientoFiadoConfiguration : IEntityTypeConfiguration<MovimientoFiado>
{
    public void Configure(EntityTypeBuilder<MovimientoFiado> builder)
    {
        builder.ToTable("MovimientosFiado");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FechaUtc).IsRequired();
        builder.Property(x => x.ClienteFiadoId).IsRequired();
        builder.Property(x => x.VentaId);
        builder.Property(x => x.Tipo).HasConversion<int>().IsRequired();
        builder.Property(x => x.Monto).HasColumnType("decimal(18,2)").IsRequired();

        builder.HasOne<ClienteFiado>()
            .WithMany()
            .HasForeignKey(x => x.ClienteFiadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Venta>()
            .WithMany()
            .HasForeignKey(x => x.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FechaUtc);
        builder.HasIndex(x => x.ClienteFiadoId);
        builder.HasIndex(x => x.VentaId);
    }
}
