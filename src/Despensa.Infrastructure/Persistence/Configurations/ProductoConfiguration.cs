using Despensa.Domain.Productos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Productos");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(Producto.NombreMaxLength).IsRequired();
        builder.Property(x => x.CodigoBarras).HasMaxLength(Producto.CodigoBarrasMaxLength);
        builder.Property(x => x.PrecioCosto).HasColumnType("decimal(18,2)");
        builder.Property(x => x.CodigoProveedor).HasMaxLength(Producto.CodigoProveedorMaxLength);
        builder.Property(x => x.UnidadesPorCaja);
        builder.Property(x => x.GananciaPorcentaje).HasColumnType("decimal(18,2)");
        builder.Property(x => x.Categoria).HasMaxLength(Producto.CategoriaMaxLength).IsRequired();
        builder.Property(x => x.PrecioVenta).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.TipoVenta).HasConversion<int>().IsRequired();
        builder.Property(x => x.StockActual).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.StockMinimo).HasColumnType("decimal(18,3)").IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        builder.Property(x => x.FechaCreacionUtc).IsRequired();
        builder.Property(x => x.FechaActualizacionUtc).IsRequired();

        builder.HasOne(x => x.Proveedor)
            .WithMany()
            .HasForeignKey(x => x.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CodigoBarras)
            .IsUnique()
            .HasFilter("[CodigoBarras] IS NOT NULL");
        builder.HasIndex(x => x.Nombre);
        builder.HasIndex(x => x.Categoria);
        builder.HasIndex(x => x.ProveedorId);
    }
}
