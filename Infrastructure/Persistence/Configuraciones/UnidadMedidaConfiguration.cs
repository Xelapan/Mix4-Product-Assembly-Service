using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class UnidadMedidaConfiguration : IEntityTypeConfiguration<UnidadMedida>
{
    public void Configure(EntityTypeBuilder<UnidadMedida> builder)
    {
        builder.ToTable("Gen_UnidadMedida", t => t.ExcludeFromMigrations());
        builder.HasKey(u => u.IdUnidadMedida);
        builder.Property(u => u.IdUnidadMedida).ValueGeneratedNever();
        builder.Property(u => u.Nombre).HasMaxLength(100);
    }
}
