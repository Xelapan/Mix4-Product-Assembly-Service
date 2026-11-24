using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class FormulacionConfiguration : IEntityTypeConfiguration<Formulacion>
{
    public void Configure(EntityTypeBuilder<Formulacion> builder)
    {
        builder.ToTable("Pro_Formulacion", t => t.ExcludeFromMigrations());
        builder.HasKey(f => f.IdFormulacion);
        builder.Property(f => f.IdFormulacion).ValueGeneratedNever();
        builder.Property(f => f.IdArticulo);
        builder.Property(f => f.IdEstado);
        builder.Property(f => f.Debaja);
        builder.HasOne(f => f.Articulo).WithMany().HasForeignKey(f => f.IdArticulo);
    }
}
