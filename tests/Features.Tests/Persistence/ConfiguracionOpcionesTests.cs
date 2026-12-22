using Features.Tests.Infraestructura;
using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Persistence;

public class ConfiguracionOpcionesTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;

    public ConfiguracionOpcionesTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(_fixture.ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;
        return new EnsambleCafDbContext(options);
    }

    [Fact]
    public async Task ObtenerAsync_Pollo15709_Devuelve3TiposConOpcionesYFormulaAutorizada()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(15709);

        config.IdPlatillo.ShouldBe(15709);
        config.TieneFormulaAutorizada.ShouldBeTrue();
        config.EsPlatoFuerte.ShouldBeTrue();

        // 3 tipos configurados en la semilla: Guarnicion 1, Bebida, 16 Pan con/sin mantequilla
        config.OpcionesPorTipo.Count.ShouldBe(3);

        // Validar que permite opciones
        config.PermiteOpcion("507f0241-5b99-11e3-871b-94de8058637a", 6469).ShouldBeTrue(); // Guarnicion 1: Ensalada mixta
        config.PermiteOpcion("dd1391bb-c488-11e2-a2ad-002719b373e4", 18182).ShouldBeTrue(); // Bebida: Limonada cardamomo
        config.PermiteOpcion("45ba433e-f259-4a39-95ff-d6eafb313cea", 6545).ShouldBeTrue(); // Pan: Pan con ajo
    }

    [Fact]
    public async Task ObtenerAsync_CordonBleu6508_Devuelve6TiposConOpciones()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(6508);

        config.IdPlatillo.ShouldBe(6508);
        config.TieneFormulaAutorizada.ShouldBeTrue();
        config.EsPlatoFuerte.ShouldBeTrue();

        // 6 tipos configurados en la semilla: Guarnicion 1, Guarnicion 2, Bebida, 16 Pan, Pan, Sopa
        config.OpcionesPorTipo.Count.ShouldBe(6);
    }

    [Fact]
    public async Task ObtenerAsync_PlatilloSinFormula80600_TieneFormulaAutorizadaFalse()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(80600);

        config.IdPlatillo.ShouldBe(80600);
        config.TieneFormulaAutorizada.ShouldBeFalse();
        config.EsPlatoFuerte.ShouldBeFalse();
    }

    [Fact]
    public async Task Opciones_dadas_de_baja_en_Gen_Articulo_se_excluyen_en_ConfiguracionOpciones_y_Handler()
    {
        const int idOpcionBaja = 80999;
        const string aliasOpcionBaja = "POS-80999-BAJA";
        const string idOpcion = "99999999-9999-9999-9999-999999999999";
        const string idTipoGuarnicion = "507f0241-5b99-11e3-871b-94de8058637a";
        const string aliasPadrePollo = "A7B9259F-6A1E-4A31-A72E-B683AD32D492";

        await using (var conn = new SqlConnection(_fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = {idOpcionBaja})
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio, AliasPos, Debaja)
                    VALUES ({idOpcionBaja}, '80999', 'Opcion De Baja', 0, 0, '{aliasOpcionBaja}', GETDATE());
                IF NOT EXISTS (SELECT 1 FROM dbo.Pro_Formulacion WHERE IdArticulo = {idOpcionBaja})
                    INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja)
                    VALUES ({idOpcionBaja}, 4, NULL);
                IF NOT EXISTS (SELECT 1 FROM dbo.Pos_Opcion WHERE IdOpcion = '{idOpcion}')
                    INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja)
                    VALUES ('{idOpcion}', '{aliasPadrePollo}', '{idTipoGuarnicion}', '{aliasOpcionBaja}', NULL);
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        try
        {
            await using var db = CrearDbContext();
            IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);
            var config = await servicio.ObtenerAsync(15709);
            config.PermiteOpcion(idTipoGuarnicion, idOpcionBaja).ShouldBeFalse();

            var mapperConfig = new MapperConfiguration(
                cfg => cfg.AddProfile<OpcionesPlatilloProfile>());
            var handler = new ObtenerOpcionesPlatilloHandler(db, mapperConfig.CreateMapper());
            var tipos = await handler.Handle(new ObtenerOpcionesPlatilloQuery(15709), CancellationToken.None);
            tipos.SelectMany(t => t.Opciones).Any(o => o.IdArticulo == idOpcionBaja).ShouldBeFalse();
        }
        finally
        {
            await using var conn = new SqlConnection(_fixture.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                DELETE FROM dbo.Pos_Opcion WHERE IdOpcion = '{idOpcion}';
                DELETE FROM dbo.Pro_Formulacion WHERE IdArticulo = {idOpcionBaja};
                DELETE FROM dbo.Gen_Articulo WHERE IdArticulo = {idOpcionBaja};
                """;
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Pos_Opcion_con_IdOpcionTipo_no_GUID_no_falla_8169_y_devuelve_opciones_validas()
    {
        var dbName = $"MixTest_8169_{Guid.NewGuid():N}";
        var builder = new SqlConnectionStringBuilder(_fixture.ConnectionString);
        var masterConnStr = new SqlConnectionStringBuilder(builder.ConnectionString) { InitialCatalog = "master" }.ConnectionString;
        var testConnStr = new SqlConnectionStringBuilder(builder.ConnectionString) { InitialCatalog = dbName }.ConnectionString;

        await using (var masterConn = new SqlConnection(masterConnStr))
        {
            await masterConn.OpenAsync();
            await using var cmd = masterConn.CreateCommand();
            cmd.CommandText = $"CREATE DATABASE [{dbName}];";
            await cmd.ExecuteNonQueryAsync();
        }

        try
        {
            await using (var conn = new SqlConnection(testConnStr))
            {
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE dbo.Gen_Articulo (
                        IdArticulo INT NOT NULL PRIMARY KEY,
                        Codigo VARCHAR(50) NULL,
                        Nombre VARCHAR(200) NOT NULL,
                        Costo DECIMAL(18,5) NOT NULL DEFAULT 0,
                        Precio DECIMAL(18,5) NOT NULL DEFAULT 0,
                        AliasPos VARCHAR(36) NULL,
                        IdCategoriaArticulo INT NULL,
                        Debaja DATETIME NULL,
                        IdCategoriaPos CHAR(36) NULL
                    );
                    CREATE TABLE dbo.Pro_Formulacion (
                        IdFormulacion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        IdArticulo INT NOT NULL,
                        IdEstado INT NOT NULL,
                        Debaja DATETIME NULL
                    );
                    CREATE TABLE dbo.Pos_OpcionTipo (
                        idopciontipo UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                        nombre VARCHAR(100) NOT NULL,
                        debaja DATETIME NULL
                    );
                    CREATE TABLE dbo.Pos_Opcion (
                        IdOpcion VARCHAR(36) NOT NULL PRIMARY KEY,
                        IdArticuloPadre VARCHAR(36) NULL,
                        IdOpcionTipo VARCHAR(36) NOT NULL,
                        IdArticulo VARCHAR(36) NOT NULL,
                        Debaja DATETIME NULL
                    );
                    """;
                await cmd.ExecuteNonQueryAsync();

                await using var spCmd = conn.CreateCommand();
                spCmd.CommandText = """
                    CREATE PROCEDURE dbo.Pos_BusquedaOpcion
                        @TipoBusqueda INT = 0,
                        @idarticulo VARCHAR(36) = NULL,
                        @idopciontipo VARCHAR(36) = NULL
                    AS
                    BEGIN
                        IF (@TipoBusqueda = 1)
                        BEGIN
                            SELECT ot.nombre OpcionTipo, o.IdOpcionTipo
                            FROM dbo.Pos_Opcion o
                            INNER JOIN dbo.Gen_Articulo a ON o.IdArticulo = a.AliasPos
                            INNER JOIN dbo.Pos_OpcionTipo ot ON o.IdOpcionTipo = ot.idopciontipo
                            WHERE o.IdArticuloPadre = @idarticulo AND o.Debaja IS NULL
                            GROUP BY ot.nombre, o.IdOpcionTipo
                            ORDER BY ot.nombre ASC;
                        END
                        IF (@TipoBusqueda = 2)
                        BEGIN
                            SELECT o.IdOpcion, a.IdArticulo, a.Nombre, a.AliasPos
                            FROM dbo.Pos_Opcion o
                            INNER JOIN dbo.Gen_Articulo a ON o.IdArticulo = a.AliasPos
                            WHERE o.IdArticuloPadre = @idarticulo AND o.IdOpcionTipo = @idopciontipo AND o.Debaja IS NULL
                            ORDER BY a.Nombre ASC;
                        END
                    END;
                    """;
                await spCmd.ExecuteNonQueryAsync();

                await using var seedCmd = conn.CreateCommand();
                seedCmd.CommandText = """
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, AliasPos, IdCategoriaArticulo, Costo, Precio, Debaja) VALUES
                    (21873, '21873', 'Pollo al chimichurri', '23d857a6-a1c0-4e79-97b6-0b988c6b7390', 19, 0, 45, NULL),
                    (28723, '28723', 'Arroz Guar', 'a24a7be7-34ad-4e98-863b-c2f31fd085ad', NULL, 0, 0, NULL);

                    INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja) VALUES
                    (21873, 4, NULL),
                    (28723, 4, NULL);

                    INSERT INTO dbo.Pos_OpcionTipo (idopciontipo, nombre, debaja) VALUES
                    ('91ae143f-71ee-44ba-9192-8ba1a86c0e93', '10 Guarnicion 1', NULL);

                    INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
                    ('1BFBA551-0AAD-4368-9DC1-C69FE44649DD', '23d857a6-a1c0-4e79-97b6-0b988c6b7390', '91ae143f-71ee-44ba-9192-8ba1a86c0e93', 'a24a7be7-34ad-4e98-863b-c2f31fd085ad', NULL),
                    ('B7C065C5-16D4-4C22-832D-BFBA70174284', '23d857a6-a1c0-4e79-97b6-0b988c6b7390', '10', 'a24a7be7-34ad-4e98-863b-c2f31fd085ad', NULL);
                    """;
                await seedCmd.ExecuteNonQueryAsync();
            }

            var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
                .UseSqlServer(testConnStr, o => o.UseCompatibilityLevel(130))
                .Options;
            await using var db = new EnsambleCafDbContext(options);

            IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);
            var config = await servicio.ObtenerAsync(21873);
            config.TieneFormulaAutorizada.ShouldBeTrue();
            config.EsPlatoFuerte.ShouldBeTrue();
            config.OpcionesPorTipo.Count.ShouldBe(1);
            config.PermiteOpcion("91ae143f-71ee-44ba-9192-8ba1a86c0e93", 28723).ShouldBeTrue();

            var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<OpcionesPlatilloProfile>());
            var handler = new ObtenerOpcionesPlatilloHandler(db, mapperConfig.CreateMapper());
            var tipos = await handler.Handle(new ObtenerOpcionesPlatilloQuery(21873), CancellationToken.None);
            tipos.ShouldHaveSingleItem();
            tipos[0].Nombre.ShouldBe("10 Guarnicion 1");
            tipos[0].Opciones.ShouldHaveSingleItem().IdArticulo.ShouldBe(28723);
        }
        finally
        {
            await using var masterConn = new SqlConnection(masterConnStr);
            await masterConn.OpenAsync();
            await using var dropCmd = masterConn.CreateCommand();
            dropCmd.CommandText = $"""
                IF DB_ID('{dbName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{dbName}];
                END
                """;
            await dropCmd.ExecuteNonQueryAsync();
        }
    }
}
