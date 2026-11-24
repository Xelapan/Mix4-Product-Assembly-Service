-- ==============================================================
-- DDL y datos de prueba del legado Mix3 para la feature 007
-- Origen: Gen_UnidadMedida y Gen_Multiplos de MIXJulio
-- Alcance: unidades de medida y multiplos (tipo 1 y tipo 2 de prueba)
-- ==============================================================

IF OBJECT_ID('dbo.Gen_UnidadMedida', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Gen_UnidadMedida (
        IdUnidadMedida INT NOT NULL PRIMARY KEY,
        Nombre VARCHAR(100) NOT NULL
    );
END
GO

IF OBJECT_ID('dbo.Gen_Multiplos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Gen_Multiplos (
        IdArticulo INT NOT NULL,
        IdUnidadMedida INT NOT NULL,
        IdTipoMultiplo INT NOT NULL,
        Multiplo DECIMAL(18,5) NOT NULL DEFAULT 1,
        PRIMARY KEY (IdArticulo, IdUnidadMedida, IdTipoMultiplo)
    );
END
GO

-- --------------------------------------------------------------
-- Unidades de medida (1: unidad, 2: libra, 3: galón, 4: litro, 5: onza)
-- --------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_UnidadMedida WHERE IdUnidadMedida = 1)
    INSERT INTO dbo.Gen_UnidadMedida (IdUnidadMedida, Nombre) VALUES (1, 'unidad');
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_UnidadMedida WHERE IdUnidadMedida = 2)
    INSERT INTO dbo.Gen_UnidadMedida (IdUnidadMedida, Nombre) VALUES (2, 'libra');
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_UnidadMedida WHERE IdUnidadMedida = 3)
    INSERT INTO dbo.Gen_UnidadMedida (IdUnidadMedida, Nombre) VALUES (3, 'galón');
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_UnidadMedida WHERE IdUnidadMedida = 4)
    INSERT INTO dbo.Gen_UnidadMedida (IdUnidadMedida, Nombre) VALUES (4, 'litro');
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_UnidadMedida WHERE IdUnidadMedida = 5)
    INSERT INTO dbo.Gen_UnidadMedida (IdUnidadMedida, Nombre) VALUES (5, 'onza');
GO

-- --------------------------------------------------------------
-- Gen_Multiplos tipo 1 (unidad por defecto del artículo)
-- Materias primas del 1052 y del 1053 con R3
--
-- Materia prima del 1053 elegida SIN fila tipo 1 para probar unidad vacía (FR-004):
-- IdArticulo 80414 (cilantro).
-- --------------------------------------------------------------

-- Materias primas del 1052 (las 14 de Documento1052):
-- 19690: pechuga pollo bandeja (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 19690 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (19690, 2, 1, 1.00000);
-- 460: tocino perry (libra en inventario/costo, receta en oz convertida)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 460 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (460, 2, 1, 1.00000);
-- 25461: chuleta ahumada (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 25461 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (25461, 2, 1, 1.00000);
-- 18130: pr esencia limon cardamomo (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 18130 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (18130, 2, 1, 1.00000);
-- 14492: pr lechuga escarola (tipo 1 = libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 14492 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (14492, 2, 1, 1.00000);
-- 14492: pr lechuga escarola (tipo 2 = onza, para verificar que solo se lee tipo 1)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 14492 AND IdUnidadMedida = 5 AND IdTipoMultiplo = 2)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (14492, 5, 2, 16.00000);
-- 6374: Pan Q0.50 (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 6374 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (6374, 1, 1, 1.00000);
-- 451: tomate rojo (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 451 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (451, 2, 1, 1.00000);
-- 1855: pr aderezo mil islas (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 1855 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (1855, 2, 1, 1.00000);
-- 1852: pr relleno champinon (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 1852 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (1852, 2, 1, 1.00000);
-- 620: cebolla (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 620 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (620, 2, 1, 1.00000);
-- 635: aceite girasol (galón)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 635 AND IdUnidadMedida = 3 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (635, 3, 1, 1.00000);
-- 2106: zanahoria (libra en inventario/costo, receta en oz convertida)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 2106 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (2106, 2, 1, 1.00000);
-- 412: arroz precocido gallo dorado (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 412 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (412, 2, 1, 1.00000);
-- 407: pr salsa vino (libra en inventario/costo, receta en oz convertida)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 407 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (407, 2, 1, 1.00000);

-- Materias primas del 1053 con R3 (DoblesCalculo1053):
-- 80401: pr cordon blue (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80401 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80401, 1, 1, 1.00000);
-- 80402: pr chuchito salsa roja (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80402 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80402, 1, 1, 1.00000);
-- 80403: huevo cafeteria granja azul (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80403 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80403, 1, 1, 1.00000);
-- 80404: pr salsa tomate (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80404 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80404, 2, 1, 1.00000);
-- 80405: queso seco zacapa (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80405 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80405, 2, 1, 1.00000);
-- 80406: jamon pavo alemana (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80406 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80406, 2, 1, 1.00000);
-- 80407: pr frijol volteado (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80407 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80407, 2, 1, 1.00000);
-- 80408: cafe tostado mezcla (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80408 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80408, 2, 1, 1.00000);
-- 80409: crema trebolac (litro)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80409 AND IdUnidadMedida = 4 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80409, 4, 1, 1.00000);
-- 80410: sandia (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80410 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80410, 1, 1, 1.00000);
-- 80411: chorizo alemana (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80411 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80411, 2, 1, 1.00000);
-- 80412: frijol colorado (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80412 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80412, 2, 1, 1.00000);
-- 80413: chile pimiento rojo (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80413 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80413, 2, 1, 1.00000);
-- 80415: platano unidad (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80415 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80415, 1, 1, 1.00000);
-- 80416: pr macedonia vegetales (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80416 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80416, 2, 1, 1.00000);
-- 80417: ajo (libra)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80417 AND IdUnidadMedida = 2 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80417, 2, 1, 1.00000);
-- 80418: pr sandia decoracion (unidad)
IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Multiplos WHERE IdArticulo = 80418 AND IdUnidadMedida = 1 AND IdTipoMultiplo = 1)
    INSERT INTO dbo.Gen_Multiplos (IdArticulo, IdUnidadMedida, IdTipoMultiplo, Multiplo) VALUES (80418, 1, 1, 1.00000);
GO
