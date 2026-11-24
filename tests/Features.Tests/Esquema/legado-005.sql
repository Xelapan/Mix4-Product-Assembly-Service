-- ==============================================================
-- DDL mínimo del legado Mix3 para la feature 005 (consultas de documentos)
-- Origen: aspnet_Users de MIXJulio (solo las columnas que lee la aplicación)
-- Alcance: solo estructura, sin datos; los datos los siembra SiembraConsultas
-- ==============================================================

-- --------------------------------------------------------------
-- Tabla [dbo].[aspnet_Users] (mínima: UserId y UserName)
-- --------------------------------------------------------------
IF OBJECT_ID('dbo.aspnet_Users', 'U') IS NOT NULL DROP TABLE dbo.aspnet_Users;
CREATE TABLE [dbo].[aspnet_Users] (
    [UserId] [uniqueidentifier] NOT NULL,
    [UserName] [nvarchar](256) NOT NULL,
    CONSTRAINT [PK_aspnet_Users] PRIMARY KEY ([UserId])
);
