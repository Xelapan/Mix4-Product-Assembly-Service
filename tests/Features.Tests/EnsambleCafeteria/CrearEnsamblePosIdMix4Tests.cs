using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[CollectionDefinition("IdMix4")]
public sealed class IdMix4Collection : ICollectionFixture<BaseDatosFixture>;

/// <summary>
/// Id de usuario de Mix4 en el ensamble: el claim <c>ClaimTypes.NameIdentifier</c> del token se
/// guarda en <c>Pro_EnsambleCaf.IdUsuarioMix4</c> al crear. Sin claim queda <c>NULL</c>; con un valor no entero se
/// rechaza con 403 y no se crea el ensamble. Colección propia con su contenedor.
/// </summary>
[Collection("IdMix4")]
public class CrearEnsamblePosIdMix4Tests(BaseDatosFixture fixture)
{
    private readonly ApiFactory _factory = new(fixture);

    /// <summary>
    /// Token de prueba del usuario A con los mismos <c>Issuer</c>, <c>Audience</c> y clave de <see cref="TokenPruebas"/> y,
    /// si se indica, el claim <c>NameIdentifier</c>. El nombre es genérico: nunca se usan datos de tokens reales.
    /// </summary>
    private static string GenerarToken(string? nameIdentifier)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TokenPruebas.ClavePrueba));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

        var claims = new List<Claim>
        {
            new("UserMix3Id", TokenPruebas.UsuarioAId),
            new("name", "Usuario Cafeteria Esperanza"),
        };
        if (nameIdentifier is not null)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, nameIdentifier));

        var token = new JwtSecurityToken(
            issuer: TokenPruebas.Issuer,
            audience: TokenPruebas.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private HttpClient CrearCliente(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(fixture.ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;
        return new EnsambleCafDbContext(options);
    }

    [Fact]
    public async Task Crear_ConNameIdentifier3096_GuardaIdUsuarioMix4()
    {
        var client = CrearCliente(GenerarToken("3096"));

        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Created);
        var idEnsamblePos = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        await using var db = CrearDbContext();
        var ensamblePos = await db.EnsamblesPos.AsNoTracking().SingleAsync(d => d.IdEnsamblePos == idEnsamblePos);
        ensamblePos.IdUsuarioMix4.ShouldBe(3096);
        ensamblePos.IdUsuario.ShouldBe(TokenPruebas.UsuarioAId);
    }

    [Fact]
    public async Task Crear_ConTokenSinNameIdentifier_GuardaNull()
    {
        // Token de TokenPruebas: no trae el claim (los tokens estándar siguen funcionando).
        var client = CrearCliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Created);
        var idEnsamblePos = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        await using var db = CrearDbContext();
        var ensamblePos = await db.EnsamblesPos.AsNoTracking().SingleAsync(d => d.IdEnsamblePos == idEnsamblePos);
        ensamblePos.IdUsuarioMix4.ShouldBeNull();
    }

    [Fact]
    public async Task Crear_ConNameIdentifierNoEntero_Devuelve403SinCrearEnsamble()
    {
        var client = CrearCliente(GenerarToken("abc"));
        await using var db = CrearDbContext();
        var antes = await db.EnsamblesPos.CountAsync();

        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await db.EnsamblesPos.CountAsync()).ShouldBe(antes);
    }
}
