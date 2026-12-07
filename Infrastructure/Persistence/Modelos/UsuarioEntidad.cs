namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Asignación de bodegas/entidades por usuario en Mix3 (<c>Sis_UsuarioEntidades</c>), solo lectura.</summary>
public sealed class UsuarioEntidad
{
    public Guid? IdUsuario { get; set; }
    public int? IdEntidad { get; set; }
    public int IdTipo { get; set; }
    public DateTime? Debaja { get; set; }
}
