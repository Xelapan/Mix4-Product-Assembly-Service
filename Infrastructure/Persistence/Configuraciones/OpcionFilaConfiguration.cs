using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class OpcionFilaConfiguration : IEntityTypeConfiguration<OpcionFila>
{
    public void Configure(EntityTypeBuilder<OpcionFila> builder)
    {
        builder.HasNoKey().ToView(null);
    }
}
