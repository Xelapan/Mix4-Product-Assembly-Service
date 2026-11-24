using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class EntidadConfiguration : IEntityTypeConfiguration<Entidad>
{
    public void Configure(EntityTypeBuilder<Entidad> builder)
    {
        builder.ToTable("Gen_Entidad", t => t.ExcludeFromMigrations());
        builder.HasKey(e => e.IdEntidad);
        builder.Property(e => e.IdEntidad).ValueGeneratedNever();
    }
}
