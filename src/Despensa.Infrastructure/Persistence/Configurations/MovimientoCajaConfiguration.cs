using Despensa.Domain.Caja;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class MovimientoCajaConfiguration : IEntityTypeConfiguration<MovimientoCaja>
{
    public void Configure(EntityTypeBuilder<MovimientoCaja> builder)
    {
        builder.ToTable("MovimientosCaja");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FechaUtc).IsRequired();
        builder.Property(x => x.VentaId).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<int>().IsRequired();
        builder.Property(x => x.MedioPago).HasConversion<int>().IsRequired();
        builder.Property(x => x.Monto).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Concepto).HasMaxLength(MovimientoCaja.ConceptoMaxLength).IsRequired();

        builder.HasOne<Venta>()
            .WithMany()
            .HasForeignKey(x => x.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FechaUtc);
        builder.HasIndex(x => x.VentaId);
    }
}
