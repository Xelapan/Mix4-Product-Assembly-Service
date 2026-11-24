using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class EnsambleConfiguration : IEntityTypeConfiguration<Ensamble>
{
    public void Configure(EntityTypeBuilder<Ensamble> builder)
    {
        builder.ToTable("Pro_Ensamble", t => t.ExcludeFromMigrations());
        builder.HasKey(e => e.IdEnsamble);
        builder.Property(e => e.IdEnsamble).ValueGeneratedOnAdd();
    }
}
