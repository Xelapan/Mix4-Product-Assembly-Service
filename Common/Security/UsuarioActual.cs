using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using mix4_product_assembly_service.Common.Exceptions;

namespace mix4_product_assembly_service.Common.Security;

public class UsuarioActual(IHttpContextAccessor httpContextAccessor) : IUsuarioActual
{
    public string IdUsuarioMix3
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            var claim = user?.FindFirst("UserMix3Id");
            if (claim == null || string.IsNullOrWhiteSpace(claim.Value))
            {
                throw new AccesoDenegadoException("No se encontró la identidad del usuario en la sesión.");
            }
            return claim.Value;
        }
    }

    /// <summary>
    /// Claim <c>ClaimTypes.NameIdentifier</c>: ausente → <c>null</c>; presente pero no entero → 403.
    /// </summary>
    public int? IdUsuarioMix4
    {
        get
        {
            var claim = httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null || string.IsNullOrWhiteSpace(claim.Value))
            {
                return null;
            }

            if (!int.TryParse(claim.Value, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out var id))
            {
                throw new AccesoDenegadoException("El identificador de usuario de Mix4 de la sesión no es válido.");
            }
            return id;
        }
    }

    public bool TieneRol(string rol)
    {
        var user = httpContextAccessor.HttpContext?.User;
        return !string.IsNullOrWhiteSpace(rol) && user is not null && user.Claims.Any(c =>
            (c.Type == ClaimTypes.Role || c.Type == "role") && string.Equals(c.Value, rol, StringComparison.OrdinalIgnoreCase));
    }

    public string Nombre
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            var claim = user?.FindFirst("name") ?? user?.FindFirst(ClaimTypes.Name);
            return claim?.Value ?? string.Empty;
        }
    }
}
