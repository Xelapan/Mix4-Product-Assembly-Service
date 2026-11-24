namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Usuario de Mix3 (<c>aspnet_Users</c>), de solo lectura: <c>UserId</c> es el id que el ensamble guarda como texto en
/// <c>IdUsuario</c> y <c>UserName</c> el nombre que muestran las consultas.
/// </summary>
public sealed class Usuario
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
}
