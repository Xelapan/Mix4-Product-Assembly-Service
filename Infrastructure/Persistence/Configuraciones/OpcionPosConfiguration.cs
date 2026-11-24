using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class OpcionPosConfiguration : IEntityTypeConfiguration<OpcionPos>
{
    public void Configure(EntityTypeBuilder<OpcionPos> builder)
    {
        builder.ToTable("Pos_Opcion", t => t.ExcludeFromMigrations());
        builder.HasKey(o => o.IdOpcion);
    }
}
