using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

internal sealed class BodegaUsuarioFilaConfiguration : IEntityTypeConfiguration<BodegaUsuarioFila>
{
    public void Configure(EntityTypeBuilder<BodegaUsuarioFila> builder)
    {
        builder.HasNoKey().ToView(null);
    }
}
