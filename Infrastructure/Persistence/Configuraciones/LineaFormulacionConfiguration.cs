using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

/// <summary>Resultado de <c>Pro_ObtenerFormulacion</c>: sin llave y sin tabla ni vista (no entra en migraciones).</summary>
internal sealed class LineaFormulacionConfiguration : IEntityTypeConfiguration<LineaFormulacion>
{
    public void Configure(EntityTypeBuilder<LineaFormulacion> builder)
    {
        builder.HasNoKey().ToView(null);
        builder.Property(l => l.IdItemMP);
        builder.Property(l => l.ItemMp);
        builder.Property(l => l.CantidadMP).HasPrecision(18, 5);
        builder.Property(l => l.Costo).HasPrecision(18, 5);
        builder.Property(l => l.Gasto);
        builder.Property(l => l.ControlExistencias);
    }
}
