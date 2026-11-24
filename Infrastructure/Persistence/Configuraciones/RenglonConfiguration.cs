using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

public class RenglonConfiguration : IEntityTypeConfiguration<Renglon>
{
    public void Configure(EntityTypeBuilder<Renglon> builder)
    {
        builder.ToTable("Pro_EnsambleCafDetalle", t =>
        {
            t.HasCheckConstraint("CK_Pro_EnsambleCafDetalle_Cantidad", "Cantidad > 0");
        });

        builder.HasKey(r => r.IdRenglon);
        builder.Property(r => r.IdRenglon)
            .HasColumnName("IdRenglon")
            .ValueGeneratedOnAdd();

        builder.Property(r => r.IdEnsamblePos)
            .HasColumnName("IdDocumento")
            .IsRequired();

        builder.Property(r => r.IdPlatillo)
            .HasColumnName("IdPlatillo")
            .IsRequired();

        builder.Property(r => r.Cantidad)
            .HasConversion(
                c => c.Valor,
                v => new Cantidad(v))
            .HasColumnName("Cantidad")
            .HasColumnType("decimal(18,5)")
            .IsRequired();

        builder.Property(r => r.Firma)
            .HasConversion(
                f => f.Valor,
                v => FirmaRenglon.DesdeValor(v))
            .HasColumnName("Firma")
            .HasMaxLength(400)
            .IsUnicode(false)
            .IsRequired();

        builder.OwnsMany(r => r.Opciones, ob =>
        {
            ob.ToTable("Pro_EnsambleCafDetalleOpcion");
            ob.WithOwner().HasForeignKey("IdRenglon");
            ob.Property<int>("IdRenglon").HasColumnName("IdRenglon");
            ob.Property(o => o.IdOpcionTipo)
                .HasColumnName("IdOpcionTipo")
                .HasMaxLength(36)
                .IsUnicode(false)
                .IsRequired();
            ob.Property(o => o.IdArticulo)
                .HasColumnName("IdArticulo")
                .IsRequired();
            ob.HasKey("IdRenglon", "IdOpcionTipo", "IdArticulo");
        });

        builder.Navigation(r => r.Opciones)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
