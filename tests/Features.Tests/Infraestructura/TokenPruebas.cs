using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Features.Tests.Infraestructura;

public static class TokenPruebas
{
    public const string ClavePrueba = "clave-super-secreta-para-pruebas-unitarias-con-hs512-de-al-menos-64-bytes-de-longitud-requerida";
    public const string Issuer = "https://mix4.xelapan.net";
    public const string Audience = "https://mix4.xelapan.net";

    public const string UsuarioAId = "a1111111-1111-1111-1111-111111111111";
    public const string UsuarioBId = "b2222222-2222-2222-2222-222222222222";
    public const string UsuarioSinBodegasId = "c3333333-3333-3333-3333-333333333333";

    /// <summary>Rol de revisión del destino y los tres revisores sembrados en <c>mix3-minimo.sql</c>.</summary>
    public const string RolRevision = "INV_ensamblePos.Validar";
    public const string RevisorId = "d4444444-4444-4444-4444-444444444444";
    public const string RevisorSoloGthId = "e5555555-5555-5555-5555-555555555555";
    public const string RevisorSoloParqueId = "a7777777-7777-7777-7777-777777777777";

    /// <summary>Usuario de sistema de la auto-aplicación (el de configuración de las pruebas).</summary>
    public const string UsuarioSistemaId = "22d87bdd-b966-4883-92c5-f8b1348edb10";

    public static string GenerarTokenUsuarioA(string? nameIdentifier = null) =>
        GenerarToken(UsuarioAId, "Usuario Cafeteria Esperanza", nameIdentifier);

    public static string GenerarTokenUsuarioB(string? nameIdentifier = null) =>
        GenerarToken(UsuarioBId, "Usuario Cafeteria Parque Central", nameIdentifier);

    public static string GenerarTokenUsuarioSinBodegas() =>
        GenerarToken(UsuarioSinBodegasId, "Usuario Sin Bodegas");

    /// <summary>Revisor con el rol y todos los destinos asignados.</summary>
    public static string GenerarTokenRevisor(string? nameIdentifier = null) =>
        GenerarToken(RevisorId, "Revisor Destino", nameIdentifier, RolRevision);

    /// <summary>Revisor con el rol y asignado solo a GTH (70373).</summary>
    public static string GenerarTokenRevisorSoloGth() =>
        GenerarToken(RevisorSoloGthId, "Revisor Solo GTH", null, RolRevision);

    /// <summary>Con el rol de revisión y asignado solo a Cafetería Parque Central (269): no ve lo de GTH.</summary>
    public static string GenerarTokenRevisorSoloParque() =>
        GenerarToken(RevisorSoloParqueId, "Revisor Solo Parque", null, RolRevision);

    public static string GenerarToken(string userMix3Id, string nombre, string? nameIdentifier = null, params string[] roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ClavePrueba));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

        var claims = new List<Claim>
        {
            new("UserMix3Id", userMix3Id),
            new("name", nombre),
            new(ClaimTypes.Name, nombre)
        };

        if (nameIdentifier is not null)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, nameIdentifier));

        foreach (var rol in roles)
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
