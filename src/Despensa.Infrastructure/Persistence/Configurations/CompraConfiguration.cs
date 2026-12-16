using Despensa.Domain.Compras;
using Despensa.Domain.Proveedores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class CompraConfiguration : IEntityTypeConfiguration<Compra>
{
    public void Configure(EntityTypeBuilder<Compra> builder)
    {
        builder.ToTable("Compras");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Numero).UseIdentityColumn();
        builder.Property(x => x.FechaUtc).IsRequired();
        builder.Property(x => x.ProveedorId).IsRequired();
        builder.Property(x => x.Comprobante).HasMaxLength(Compra.ComprobanteMaxLength);
        builder.Property(x => x.Estado).HasConversion<int>().IsRequired();
        builder.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.CantidadItems).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.FechaRecepcionUtc);

        builder.HasOne<Proveedor>()
            .WithMany()
            .HasForeignKey(x => x.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Lineas)
            .WithOne()
            .HasForeignKey(x => x.CompraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Numero).IsUnique();
        builder.HasIndex(x => x.FechaUtc);
        builder.HasIndex(x => x.ProveedorId);
        builder.HasIndex(x => x.Estado);
    }
}
