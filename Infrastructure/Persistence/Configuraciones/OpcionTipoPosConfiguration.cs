using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class OpcionTipoPosConfiguration : IEntityTypeConfiguration<OpcionTipoPos>
{
    public void Configure(EntityTypeBuilder<OpcionTipoPos> builder)
    {
        builder.ToTable("Pos_OpcionTipo", t => t.ExcludeFromMigrations());
        builder.HasKey(t => t.IdOpcionTipo);

        builder.Property(t => t.IdOpcionTipo).HasColumnName("idopciontipo");
        builder.Property(t => t.Nombre).HasColumnName("nombre");
        builder.Property(t => t.Debaja).HasColumnName("debaja");
    }
}
