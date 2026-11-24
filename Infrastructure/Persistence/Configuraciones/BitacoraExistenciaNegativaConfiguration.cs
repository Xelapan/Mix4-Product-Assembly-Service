using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class BitacoraExistenciaNegativaConfiguration : IEntityTypeConfiguration<BitacoraExistenciaNegativa>
{
    public void Configure(EntityTypeBuilder<BitacoraExistenciaNegativa> builder)
    {
        builder.ToTable("Inv_BitacoraExistenciasNegativas", t => t.ExcludeFromMigrations());
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedOnAdd();

        builder.Property(b => b.Cantidad).HasPrecision(18, 5);
        builder.Property(b => b.FechaOperacion).HasColumnType("datetime2(3)");
    }
}
