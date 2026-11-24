using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class TipoMovimientoConfiguration : IEntityTypeConfiguration<TipoMovimiento>
{
    public void Configure(EntityTypeBuilder<TipoMovimiento> builder)
    {
        builder.ToTable("Inv_TipoMov", t => t.ExcludeFromMigrations());
        builder.HasKey(t => t.IdTipoMov);
        builder.Property(t => t.IdTipoMov).ValueGeneratedNever();
        builder.Property(t => t.Factor).HasColumnName("Factor");
    }
}
