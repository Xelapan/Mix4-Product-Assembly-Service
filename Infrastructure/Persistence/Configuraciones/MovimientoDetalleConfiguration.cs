using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class MovimientoDetalleConfiguration : IEntityTypeConfiguration<MovimientoDetalle>
{
    public void Configure(EntityTypeBuilder<MovimientoDetalle> builder)
    {
        builder.ToTable("Inv_MovimientoDetalle", t => t.ExcludeFromMigrations());
        builder.HasKey(d => new { d.IdMovInventario, d.IdArticulo });
        builder.Property(d => d.IdMovInventario).ValueGeneratedNever();
        builder.Property(d => d.IdArticulo).ValueGeneratedNever();

        builder.Property(d => d.Cantidad).HasPrecision(18, 9);
        builder.Property(d => d.Precio).HasPrecision(18, 9);
        builder.Property(d => d.Costo).HasPrecision(18, 9);
    }
}
