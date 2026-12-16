using Despensa.Domain.Proveedores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class ProveedorConfiguration : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> builder)
    {
        builder.ToTable("Proveedores");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(Proveedor.NombreMaxLength).IsRequired();
        builder.Property(x => x.Rubro).HasMaxLength(Proveedor.RubroMaxLength);
        builder.Property(x => x.Contacto).HasMaxLength(Proveedor.ContactoMaxLength);
        builder.Property(x => x.Telefono).HasMaxLength(Proveedor.TelefonoMaxLength);
        builder.Property(x => x.Activo).IsRequired();
        builder.Property(x => x.FechaCreacionUtc).IsRequired();
        builder.Property(x => x.FechaActualizacionUtc).IsRequired();

        builder.HasIndex(x => x.Nombre).IsUnique();
        builder.HasIndex(x => x.Activo);
    }
}
