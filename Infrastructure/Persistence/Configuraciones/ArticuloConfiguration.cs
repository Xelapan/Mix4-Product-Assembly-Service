using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class ArticuloConfiguration : IEntityTypeConfiguration<Articulo>
{
    public void Configure(EntityTypeBuilder<Articulo> builder)
    {
        builder.ToTable("Gen_Articulo", t => t.ExcludeFromMigrations());
        builder.HasKey(a => a.IdArticulo);
        builder.Property(a => a.IdArticulo).ValueGeneratedNever();
        builder.Property(a => a.Nombre);
        builder.Property(a => a.Costo).HasPrecision(18, 5);
        builder.Property(a => a.Precio).HasPrecision(18, 5);
        builder.Property(a => a.Debaja);
        builder.Property(a => a.AliasPos);
        builder.Property(a => a.IdCategoriaArticulo);
        builder.Property(a => a.IdCategoriaPos);
    }
}
