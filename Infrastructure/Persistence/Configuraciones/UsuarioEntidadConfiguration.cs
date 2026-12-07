using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class UsuarioEntidadConfiguration : IEntityTypeConfiguration<UsuarioEntidad>
{
    public void Configure(EntityTypeBuilder<UsuarioEntidad> builder)
    {
        builder.ToTable("Sis_UsuarioEntidades", t => t.ExcludeFromMigrations());
        builder.HasNoKey();
    }
}
