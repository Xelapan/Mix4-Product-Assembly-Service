using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;

public class EnsamblePosConfiguration : IEntityTypeConfiguration<EnsamblePos>
{
    public void Configure(EntityTypeBuilder<EnsamblePos> builder)
    {
        builder.ToTable("Pro_EnsambleCaf");

        builder.HasKey(e => e.IdEnsamblePos);
        builder.Property(e => e.IdEnsamblePos)
            .HasColumnName("IdDocumento")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.IdBodega)
            .HasColumnName("IdBodega")
            .IsRequired();

        builder.Property(e => e.Destino)
            .HasConversion(
                d => d == null ? (int?)null : d.IdEntidad,
                v => v.HasValue ? new BodegaDestino(v.Value) : null)
            .HasColumnName("IdDestino")
            .IsRequired(false);

        builder.Property(e => e.Fecha)
            .HasColumnName("Fecha")
            .HasColumnType("datetime")
            .IsRequired();

        builder.Property(e => e.IdUsuario)
            .HasColumnName("IdUsuario")
            .HasMaxLength(36)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(e => e.IdUsuarioMix4)
            .HasColumnName("IdUsuarioMix4")
            .IsRequired(false);

        builder.Property(e => e.Estado)
            .HasConversion<byte>()
            .HasColumnName("Estado")
            .HasColumnType("tinyint")
            .HasDefaultValue(EstadoEnsamblePos.Borrador)
            .IsRequired()
            // Una aplicación por ensamble: el UPDATE al aplicar lleva WHERE Estado = 0 y, si otra solicitud ya lo
            // aplicó, no afecta ninguna fila (DbUpdateConcurrencyException).
            .IsConcurrencyToken();

        builder.Property(e => e.Motivo)
            .HasConversion(
                m => m == null ? (int?)null : m.Id,
                v => v.HasValue ? Motivo.Reconstruir(v.Value) : null)
            .HasColumnName("IdMotivo")
            .IsRequired(false);

        builder.Property(e => e.Observacion)
            .HasConversion(
                o => o.Texto,
                v => Observacion.De(v))
            .HasColumnName("Observaciones")
            .HasMaxLength(500)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.IdEgreso)
            .HasColumnName("IdEgreso")
            .IsRequired(false);

        builder.Property(e => e.IdIngreso)
            .HasColumnName("IdIngreso")
            .IsRequired(false);

        builder.Property(e => e.IdEnsamble)
            .HasColumnName("IdEnsamble")
            .IsRequired(false);

        builder.Property(e => e.IdRecepcion)
            .HasColumnName("IdRecepcion")
            .IsRequired(false);

        builder.Property(e => e.IdEntrega)
            .HasColumnName("IdEntrega")
            .IsRequired(false);

        builder.Property(e => e.IdMovimientoMotivo)
            .HasColumnName("IdMovimientoMotivo")
            .IsRequired(false);

        builder.Property(e => e.IdTrasladoEgreso)
            .HasColumnName("IdTrasladoEgreso")
            .IsRequired(false);

        builder.Property(e => e.IdTrasladoIngreso)
            .HasColumnName("IdTrasladoIngreso")
            .IsRequired(false);

        builder.Property(e => e.IdResponsable)
            .HasColumnName("IdResponsable")
            .IsRequired(false);

        builder.Property(e => e.FechaAplicado)
            .HasColumnName("FechaAplicado")
            .HasColumnType("datetime")
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioEnvio)
            .HasColumnName("IdUsuarioEnvio")
            .HasMaxLength(36)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioMix4Envio)
            .HasColumnName("IdUsuarioMix4Envio")
            .IsRequired(false);

        builder.Property(e => e.FechaEnvio)
            .HasColumnName("FechaEnvio")
            .HasColumnType("datetime")
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioAplico)
            .HasColumnName("IdUsuarioAplico")
            .HasMaxLength(36)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioMix4Aplico)
            .HasColumnName("IdUsuarioMix4Aplico")
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioCompletado)
            .HasColumnName("IdUsuarioCompletado")
            .HasMaxLength(36)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioMix4Completado)
            .HasColumnName("IdUsuarioMix4Completado")
            .IsRequired(false);

        builder.Property(e => e.FechaCompletado)
            .HasColumnName("FechaCompletado")
            .HasColumnType("datetime")
            .IsRequired(false);

        builder.Property(e => e.EstadoRevision)
            .HasConversion<byte>()
            .HasColumnName("EstadoRevision")
            .HasColumnType("tinyint")
            .HasDefaultValue(EstadoRevision.Pendiente)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(e => e.TipoMotivoRevision)
            .HasConversion<byte>()
            .HasColumnName("TipoMotivoRevision")
            .HasColumnType("tinyint")
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioRevision)
            .HasColumnName("IdUsuarioRevision")
            .HasMaxLength(36)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.IdUsuarioMix4Revision)
            .HasColumnName("IdUsuarioMix4Revision")
            .IsRequired(false);

        builder.Property(e => e.FechaRevision)
            .HasColumnName("FechaRevision")
            .HasColumnType("datetime")
            .IsRequired(false);

        builder.Property(e => e.MotivoRechazo)
            .HasColumnName("MotivoRechazo")
            .HasMaxLength(EnsamblePos.MaximoMotivoRechazo)
            .IsUnicode(false)
            .IsRequired(false);

        builder.Property(e => e.AplicadoAutomatico)
            .HasColumnName("AplicadoAutomatico")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.FechaProximoIntento)
            .HasColumnName("FechaProximoIntento")
            .HasColumnType("datetime")
            .IsRequired(false);

        // La auto-aplicación busca los En revisión vencidos por estado y fecha del próximo intento.
        builder.HasIndex(e => new { e.Estado, e.FechaProximoIntento })
            .HasDatabaseName("IX_Pro_EnsambleCaf_Estado_FechaProximoIntento");

        builder.HasIndex(e => new { e.Estado, e.EstadoRevision })
            .HasDatabaseName("IX_Pro_EnsambleCaf_Estado_EstadoRevision");

        builder.Property(e => e.Debaja)
            .HasColumnName("Debaja")
            .HasColumnType("datetime")
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(e => e.IdUsuarioBajaMix4)
            .HasColumnName("IdUsuarioBajaMix4")
            .IsRequired(false);

        // Filtro global: oculta los ensambles eliminados (lógicos) en todas las lecturas.
        builder.HasQueryFilter(d => d.Debaja == null);

        builder.Ignore(e => e.ObservacionFinal);

        builder.HasMany(e => e.Renglones)
            .WithOne()
            .HasForeignKey(r => r.IdEnsamblePos)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(e => e.Renglones)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
