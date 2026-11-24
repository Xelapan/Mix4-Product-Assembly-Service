using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class MovimientoConfiguration : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> builder)
    {
        builder.ToTable("Inv_Movimiento", t => t.ExcludeFromMigrations());
        builder.HasKey(m => m.IdMovInventario);
        builder.Property(m => m.IdMovInventario).ValueGeneratedOnAdd();

        builder.Property(m => m.Fecha).HasColumnType("date");
        builder.Property(m => m.TotalCosto).HasPrecision(18, 5);
        builder.Property(m => m.TotalPrecio).HasPrecision(18, 5);
        builder.Property(m => m.Observaciones).HasColumnType("text").IsUnicode(false);
        builder.Property(m => m.IdUsuario).HasColumnType("uniqueidentifier");
        builder.Property(m => m.NoFactura).HasMaxLength(50).IsUnicode(false);
        builder.Property(m => m.Serie).HasMaxLength(50).IsUnicode(false);
        builder.Property(m => m.Iva).HasPrecision(18, 5);
        builder.Property(m => m.Isr).HasPrecision(18, 5);
        builder.Property(m => m.Reclasificado).HasColumnType("bit");
    }
}
