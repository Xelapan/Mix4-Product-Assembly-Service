using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence.Configuraciones;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// DbContext del módulo. Mapea el agregado EnsamblePos (tablas Pro_EnsambleCaf*)
/// y los modelos de MIX3 (de lectura y, al aplicar un ensamble, de escritura) con ExcludeFromMigrations.
public class EnsambleCafDbContext(DbContextOptions<EnsambleCafDbContext> options) : DbContext(options)
{
    public DbSet<EnsamblePos> EnsamblesPos => Set<EnsamblePos>();
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<Formulacion> Formulaciones => Set<Formulacion>();
    public DbSet<Existencia> Existencias => Set<Existencia>();
    public DbSet<LineaFormulacion> LineasFormulacion => Set<LineaFormulacion>();
    public DbSet<Entidad> Entidades => Set<Entidad>();
    public DbSet<CategoriaArticulo> CategoriasArticulo => Set<CategoriaArticulo>();
    public DbSet<UsuarioEntidad> UsuariosEntidades => Set<UsuarioEntidad>();
    public DbSet<TipoMovimiento> TiposMovimiento => Set<TipoMovimiento>();
    public DbSet<OpcionPos> OpcionesPos => Set<OpcionPos>();
    public DbSet<OpcionTipoPos> TiposOpcionPos => Set<OpcionTipoPos>();
    public DbSet<BodegaUsuarioFila> BodegasUsuario => Set<BodegaUsuarioFila>();
    public DbSet<Usuario> UsuariosMix3 => Set<Usuario>();
    public DbSet<TipoOpcionFila> TiposOpcion => Set<TipoOpcionFila>();
    public DbSet<OpcionFila> OpcionesPlatillo => Set<OpcionFila>();
    public DbSet<UnidadArticulo> UnidadesArticulo => Set<UnidadArticulo>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();

    public DbSet<Movimiento> MovimientosInventario => Set<Movimiento>();
    public DbSet<MovimientoDetalle> DetallesMovimiento => Set<MovimientoDetalle>();
    public DbSet<Ensamble> Ensambles => Set<Ensamble>();
    public DbSet<BitacoraExistenciaNegativa> BitacoraExistenciasNegativas => Set<BitacoraExistenciaNegativa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EnsamblePosConfiguration());
        modelBuilder.ApplyConfiguration(new RenglonConfiguration());

        modelBuilder.ApplyConfiguration(new ArticuloConfiguration());
        modelBuilder.ApplyConfiguration(new FormulacionConfiguration());
        modelBuilder.ApplyConfiguration(new ExistenciaConfiguration());
        modelBuilder.ApplyConfiguration(new LineaFormulacionConfiguration());
        modelBuilder.ApplyConfiguration(new EntidadConfiguration());
        modelBuilder.ApplyConfiguration(new CategoriaArticuloConfiguration());
        modelBuilder.ApplyConfiguration(new UsuarioEntidadConfiguration());
        modelBuilder.ApplyConfiguration(new TipoMovimientoConfiguration());
        modelBuilder.ApplyConfiguration(new OpcionPosConfiguration());
        modelBuilder.ApplyConfiguration(new OpcionTipoPosConfiguration());
        modelBuilder.ApplyConfiguration(new BodegaUsuarioFilaConfiguration());
        modelBuilder.ApplyConfiguration(new UsuarioConfiguration());
        modelBuilder.ApplyConfiguration(new TipoOpcionFilaConfiguration());
        modelBuilder.ApplyConfiguration(new OpcionFilaConfiguration());
        modelBuilder.ApplyConfiguration(new UnidadArticuloConfiguration());
        modelBuilder.ApplyConfiguration(new UnidadMedidaConfiguration());

        modelBuilder.ApplyConfiguration(new MovimientoConfiguration());
        modelBuilder.ApplyConfiguration(new MovimientoDetalleConfiguration());
        modelBuilder.ApplyConfiguration(new EnsambleConfiguration());
        modelBuilder.ApplyConfiguration(new BitacoraExistenciaNegativaConfiguration());
    }
}
