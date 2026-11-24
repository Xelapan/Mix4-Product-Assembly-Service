-- ==============================================================
-- DDL legado Mix3: tablas de inventario y ensamble
-- Origen: base de datos MIXJulio
-- Fecha: 2026-10-27
-- Alcance: solo estructura, sin datos
-- Tablas: Inv_Movimiento, Inv_MovimientoDetalle, Inv_Existencias, Pro_Ensamble, Inv_BitacoraExistenciasNegativas
-- ==============================================================

-- --------------------------------------------------------------
-- Tabla [dbo].[Inv_Movimiento]
-- --------------------------------------------------------------
CREATE TABLE [dbo].[Inv_Movimiento] (
    [IdMovInventario] [int] IDENTITY(1, 1) NOT NULL,
    [Fecha] [date] NULL,
    [TotalCosto] decimal(18, 5) NOT NULL CONSTRAINT [DF_Inv_Movimientos_TotalCosto] DEFAULT ((0)),
    [TotalPrecio] decimal(18, 5) NOT NULL CONSTRAINT [DF_Inv_Movimientos_TotalPrecio] DEFAULT ((0)),
    [IdBodega] [int] NOT NULL,
    [IdEntidad] [int] NOT NULL,
    [IdFormaPago] [int] NULL,
    [IdTipoMov] [int] NOT NULL,
    [Estado] [int] NOT NULL CONSTRAINT [DF_Inv_Movimiento_Estado] DEFAULT ((0)),
    [FechaI] [datetime] NOT NULL CONSTRAINT [DF_Inv_Movimiento_FechaI] DEFAULT (getdate()),
    [Observaciones] [text] NULL,
    [Debaja] [datetime] NULL,
    [Expo] [datetime] NULL,
    [IdUsuario] [uniqueidentifier] NULL,
    [NoFactura] varchar(50) NULL,
    [Serie] varchar(50) NULL,
    [Iva] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Movimiento_Iva] DEFAULT ((0)),
    [Isr] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Movimiento_Isr] DEFAULT ((0)),
    [Reclasificado] [bit] NOT NULL CONSTRAINT [DF_Inv_Movimiento_Reclasificado] DEFAULT ((0)),
    [IdResponsableEntrega] [int] NULL,
    [IdResponsableRecibe] [int] NULL,
    [FechaPago] [date] NULL,
    [IdResponsable] [int] NULL,
    [FechaIngreso] [date] NULL,
    [IdArea] [int] NULL CONSTRAINT [DF_Inv_Movimiento_IdArea] DEFAULT (NULL),
    [IvaRetenido] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Movimiento_IvaRetenido] DEFAULT ((0)),
    [Idp] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Movimiento_Idp] DEFAULT ((0)),
    [NoGalones] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Movimiento_NoGalones] DEFAULT ((0)),
    [IdClase] [int] NULL,
    [ExpoOdoo] [datetime] NULL,
    [IdNombreCheque] [int] NULL,
    [FirmaFel] varchar(50) NULL,
    [FirmaFelAnulacion] varchar(36) NULL,
    [IdTipoDocumento] [int] NULL,
    CONSTRAINT [PK_Inv_Movimiento] PRIMARY KEY CLUSTERED ([IdMovInventario] ASC)
)
GO
-- FK a Fin_TipoDocumento omitida: FK_Inv_Movimiento_Fin_TipoDocumento ([IdTipoDocumento])
-- FK a Gen_Entidad omitida: FK_Inv_Movimiento_Gen_Entidad ([IdBodega])
-- FK a Gen_Entidad omitida: FK_Inv_Movimiento_Gen_Entidad1 ([IdEntidad])

-- --------------------------------------------------------------
-- Tabla [dbo].[Inv_MovimientoDetalle]
-- --------------------------------------------------------------
CREATE TABLE [dbo].[Inv_MovimientoDetalle] (
    [IdMovInventario] [int] NOT NULL,
    [IdArticulo] [int] NOT NULL,
    [Cantidad] decimal(18, 9) NULL CONSTRAINT [DF_Inv_DetalleMovInventario_Cantidad] DEFAULT ((0)),
    [Precio] decimal(18, 9) NULL CONSTRAINT [DF_Inv_DetalleMovInventario_Precio] DEFAULT ((0)),
    [Costo] decimal(18, 9) NULL CONSTRAINT [DF_Inv_DetalleMovInventario_Costo] DEFAULT ((0)),
    [FechaVencimiento] [date] NULL,
    CONSTRAINT [PK_Inv_MovimientoDetalle] PRIMARY KEY CLUSTERED ([IdMovInventario] ASC, [IdArticulo] ASC)
)
GO
-- FK a Gen_Articulo omitida: FK_Inv_MovimientoDetalle_Gen_Articulo ([IdArticulo])

-- --------------------------------------------------------------
-- Tabla [dbo].[Inv_Existencias]
-- --------------------------------------------------------------
CREATE TABLE [dbo].[Inv_Existencias] (
    [IdEntidad] [int] NOT NULL,
    [IdArticulo] [int] NOT NULL,
    [Cantidad] decimal(18, 5) NOT NULL CONSTRAINT [DF_Inv_Existencias_Cantidad] DEFAULT ((0)),
    [ExistenciaMinima] decimal(18, 5) NULL CONSTRAINT [DF_Inv_Existencias_ExistenciaMinima] DEFAULT ((0)),
    [FechaU] [datetime] NULL,
    [IdOrdenCompra] [int] NULL,
    [ExistenciaMaxima] decimal(18, 5) NULL,
    [DiaStockMinimo] [int] NULL,
    [DiaStockMaximo] [int] NULL,
    CONSTRAINT [PK_Inv_Existencias] PRIMARY KEY CLUSTERED ([IdEntidad] ASC, [IdArticulo] ASC)
)
GO
-- FK a Gen_Articulo omitida: FK_Inv_Existencias_Gen_Articulo ([IdArticulo])
-- FK a Gen_Entidad omitida: FK_Inv_Existencias_Gen_Entidad ([IdEntidad])
-- Trigger [ActualizarFechaU] en [dbo].[Inv_Existencias]; evento(s): INSERT, UPDATE
CREATE trigger [dbo].[ActualizarFechaU]
On [dbo].[Inv_Existencias]
after insert, update
as
	begin
	  declare 
	  @IdEntidad int,
	  @IdArticulo int;

	  select @IdEntidad = IdEntidad,@IdArticulo=IdArticulo from inserted
	  update dbo.Inv_Existencias set FechaU = GETDATE() where
	  IdEntidad= @IdEntidad and IdArticulo=@IdArticulo
	end
GO

-- --------------------------------------------------------------
-- Tabla [dbo].[Pro_Ensamble]
-- --------------------------------------------------------------
CREATE TABLE [dbo].[Pro_Ensamble] (
    [IdEnsamble] [int] IDENTITY(1, 1) NOT NULL,
    [IdIngreso] [int] NOT NULL,
    [IdEgreso] [int] NULL,
    CONSTRAINT [PK_Pro_Ensamble] PRIMARY KEY CLUSTERED ([IdEnsamble] ASC)
)
GO

-- --------------------------------------------------------------
-- Tabla [dbo].[Inv_BitacoraExistenciasNegativas]
-- --------------------------------------------------------------
CREATE TABLE [dbo].[Inv_BitacoraExistenciasNegativas] (
    [Id] [int] IDENTITY(1, 1) NOT NULL,
    [IdMovInventario] [int] NOT NULL,
    [IdArticulo] [int] NOT NULL,
    [IdEntidad] [int] NOT NULL,
    [Cantidad] decimal(18, 5) NOT NULL,
    [FechaOperacion] datetime2(3) NOT NULL CONSTRAINT [DF__Inv_Bitac__Fecha__7C48823F] DEFAULT (sysdatetime()),
    CONSTRAINT [PK__Inv_Bita__3214EC0781AE7A83] PRIMARY KEY CLUSTERED ([Id] ASC)
)
GO

-- --------------------------------------------------------------
-- Claves foraneas entre tablas incluidas
-- --------------------------------------------------------------
ALTER TABLE [dbo].[Inv_MovimientoDetalle] WITH CHECK ADD CONSTRAINT [FK_Inv_MovimientoDetalle_Inv_Movimiento] FOREIGN KEY ([IdMovInventario]) REFERENCES [dbo].[Inv_Movimiento] ([IdMovInventario])
GO
