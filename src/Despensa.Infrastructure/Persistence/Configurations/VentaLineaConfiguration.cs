using Despensa.Domain.Productos;
using Despensa.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class VentaLineaConfiguration : IEntityTypeConfiguration<VentaLinea>
{
    public void Configure(EntityTypeBuilder<VentaLinea> builder)
    {
        builder.ToTable("VentaLineas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProductoId).IsRequired();
        builder.Property(x => x.NombreProducto).HasMaxLength(Producto.NombreMaxLength).IsRequired();
        builder.Property(x => x.TipoVenta).HasConversion<int>().IsRequired();
        builder.Property(x => x.PrecioUnitario).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Cantidad).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.Subtotal).HasColumnType("decimal(18,2)").IsRequired();

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(x => x.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.VentaId);
        builder.HasIndex(x => x.ProductoId);
    }
}
