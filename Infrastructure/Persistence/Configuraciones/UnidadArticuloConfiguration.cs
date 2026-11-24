using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class UnidadArticuloConfiguration : IEntityTypeConfiguration<UnidadArticulo>
{
    public void Configure(EntityTypeBuilder<UnidadArticulo> builder)
    {
        builder.ToTable("Gen_Multiplos", t => t.ExcludeFromMigrations());
        builder.HasKey(m => new { m.IdArticulo, m.IdUnidadMedida, m.IdTipoMultiplo });
    }
}
