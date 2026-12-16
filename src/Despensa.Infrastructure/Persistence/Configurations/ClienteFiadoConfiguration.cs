using Despensa.Domain.Fiado;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Despensa.Infrastructure.Persistence.Configurations;

public sealed class ClienteFiadoConfiguration : IEntityTypeConfiguration<ClienteFiado>
{
    public void Configure(EntityTypeBuilder<ClienteFiado> builder)
    {
        builder.ToTable("ClientesFiado");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(ClienteFiado.NombreMaxLength).IsRequired();
        builder.Property(x => x.Telefono).HasMaxLength(ClienteFiado.TelefonoMaxLength);
        builder.Property(x => x.Deuda).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        builder.Property(x => x.FechaCreacionUtc).IsRequired();
        builder.Property(x => x.FechaActualizacionUtc).IsRequired();

        builder.HasIndex(x => x.Nombre).IsUnique();
        builder.HasIndex(x => x.Activo);
    }
}
