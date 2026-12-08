using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class CategoriaArticuloConfiguration : IEntityTypeConfiguration<CategoriaArticulo>
{
    public void Configure(EntityTypeBuilder<CategoriaArticulo> builder)
    {
        builder.ToTable("Gen_CategoriaArticulo", t => t.ExcludeFromMigrations());
        builder.HasKey(c => c.IdCategoriaArticulo);
        builder.Property(c => c.IdCategoriaArticulo).ValueGeneratedNever();
        builder.Property(c => c.IdPadre);
        builder.Property(c => c.Uuid).HasColumnName("uuid");
        builder.Property(c => c.Debaja);
    }
}
