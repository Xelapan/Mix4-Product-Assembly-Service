using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class ExistenciaConfiguration : IEntityTypeConfiguration<Existencia>
{
    public void Configure(EntityTypeBuilder<Existencia> builder)
    {
        // El trigger ActualizarFechaU de MIX3 se declara para que EF no use la cláusula OUTPUT al insertar.
        builder.ToTable("Inv_Existencias", t =>
        {
            t.ExcludeFromMigrations();
            t.HasTrigger("ActualizarFechaU");
        });
        builder.HasKey(e => new { e.IdEntidad, e.IdArticulo });
        builder.Property(e => e.Cantidad).HasPrecision(18, 5);
    }
}
