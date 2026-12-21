using Despensa.Domain.Compras;
using Despensa.Domain.Productos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class CompraLineaConfiguration : IEntityTypeConfiguration<CompraLinea>
{
    public void Configure(EntityTypeBuilder<CompraLinea> builder)
    {
        builder.ToTable("CompraLineas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProductoId).IsRequired();
        builder.Property(x => x.NombreProducto).HasMaxLength(Producto.NombreMaxLength).IsRequired();
        builder.Property(x => x.TipoVenta).HasConversion<int>().IsRequired();
        builder.Property(x => x.PrecioUnitario).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Cantidad).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.EsCaja).IsRequired();
        builder.Property(x => x.UnidadesPorCaja);
        builder.Property(x => x.Subtotal).HasColumnType("decimal(18,2)").IsRequired();

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(x => x.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CompraId);
        builder.HasIndex(x => x.ProductoId);
    }
}
