-- =============================================================================
-- mix3-minimo.sql: Esquema mínimo y datos semilla de Mix3 para tests de integración
-- =============================================================================

-- Tablas mínimas
IF OBJECT_ID('dbo.Sis_UsuarioEntidades', 'U') IS NOT NULL DROP TABLE dbo.Sis_UsuarioEntidades;
IF OBJECT_ID('dbo.Pos_Opcion', 'U') IS NOT NULL DROP TABLE dbo.Pos_Opcion;
IF OBJECT_ID('dbo.Pos_OpcionTipo', 'U') IS NOT NULL DROP TABLE dbo.Pos_OpcionTipo;
IF OBJECT_ID('dbo.Pro_Formulacion', 'U') IS NOT NULL DROP TABLE dbo.Pro_Formulacion;
IF OBJECT_ID('dbo.Gen_Articulo', 'U') IS NOT NULL DROP TABLE dbo.Gen_Articulo;
IF OBJECT_ID('dbo.Inv_Existencias', 'U') IS NOT NULL DROP TABLE dbo.Inv_Existencias;
IF OBJECT_ID('dbo.Inv_TipoMov', 'U') IS NOT NULL DROP TABLE dbo.Inv_TipoMov;
IF OBJECT_ID('dbo.Gen_CategoriaArticulo', 'U') IS NOT NULL DROP TABLE dbo.Gen_CategoriaArticulo;
IF OBJECT_ID('dbo.Gen_Entidad', 'U') IS NOT NULL DROP TABLE dbo.Gen_Entidad;
IF OBJECT_ID('dbo.Gen_TipoEntidad', 'U') IS NOT NULL DROP TABLE dbo.Gen_TipoEntidad;
IF OBJECT_ID('dbo.Gen_empresa', 'U') IS NOT NULL DROP TABLE dbo.Gen_empresa;

CREATE TABLE dbo.Gen_empresa (
    IdEmpresa INT NOT NULL PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL
);

CREATE TABLE dbo.Gen_TipoEntidad (
    IdTipoEntidad INT NOT NULL PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    EsBodega BIT NOT NULL DEFAULT 0
);

CREATE TABLE dbo.Gen_Entidad (
    IdEntidad INT NOT NULL PRIMARY KEY,
    Codigo VARCHAR(50) NULL,
    Nombre VARCHAR(150) NULL,
    IdTipoEntidad INT NULL,
    IdEmpresa INT NULL,
    IdTipoBodega INT NULL,
    Debaja DATETIME NULL,
    IdPadre INT NULL
);

CREATE TABLE dbo.Sis_UsuarioEntidades (
    IdUsuario UNIQUEIDENTIFIER NULL,
    IdEntidad INT NULL,
    IdTipo INT NOT NULL,
    Debaja DATETIME NULL
);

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

CREATE TABLE dbo.Gen_CategoriaArticulo (
    IdCategoriaArticulo INT NOT NULL PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    IdPadre INT NULL,
    uuid VARCHAR(36) NULL,
    Debaja DATETIME NULL
);

CREATE TABLE dbo.Pro_Formulacion (
    IdFormulacion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    IdArticulo INT NOT NULL,
    IdEstado INT NOT NULL,
    Debaja DATETIME NULL
);

CREATE TABLE dbo.Pos_OpcionTipo (
    idopciontipo VARCHAR(36) NOT NULL PRIMARY KEY,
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

CREATE TABLE dbo.Inv_TipoMov (
    IdTipoMov INT NOT NULL PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Factor INT NOT NULL DEFAULT -1,
    Debaja DATETIME NULL
);

CREATE TABLE dbo.Inv_Existencias (
    IdEntidad INT NOT NULL,
    IdArticulo INT NOT NULL,
    Cantidad DECIMAL(18,5) NOT NULL DEFAULT 0,
    CONSTRAINT PK_Inv_Existencias PRIMARY KEY (IdEntidad, IdArticulo)
);

GO

-- Procedimientos almacenados reales
CREATE OR ALTER PROCEDURE dbo.Gen_BusquedaBodegas
     @TipoBusqueda	   int,
	 @IdUsuario 	   nvarchar(36) = null,
	 @IdEmpresa int=null,
	 @IdTipoEntidad int =null,
	 @IncluirDepartamentos int= null
AS
BEGIN
	SET NOCOUNT ON;
	
	declare @Cantidad int=0;

	/*verifica si tiene bodegas asignadas
		si no tiene ninguna asume que puede acceder a todas*/
	select @Cantidad = count(*) from Gen_Entidad E
	inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
	inner join Sis_UsuarioEntidades u on e.IdEntidad=u.IdEntidad
	where T.EsBodega=1 and E.Debaja is null and u.IdUsuario=@IdUsuario
	and u.IdTipo=2

	if(@TipoBusqueda=3)/*Todas las bodegas sin importar la empresa*/
	begin
		if (@Cantidad!=0 and @IdUsuario is not null)
		begin
			select E.IdEntidad,Concat(E.Codigo,' (',em.Nombre,')') as Nombre  ,E.Codigo from Gen_Entidad E
			inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
			inner join Gen_empresa em on e.IdEmpresa=em.IdEmpresa 
			inner join Sis_UsuarioEntidades u on e.IdEntidad=u.IdEntidad 
			where T.EsBodega=1 and E.Debaja is null and u.IdTipo=2
			and u.IdUsuario=@IdUsuario order by E.Nombre;
		end
		else
		begin
			select E.IdEntidad,Concat(E.Codigo,' (',em.Nombre,')') as Nombre  ,E.Codigo from Gen_Entidad E
			inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
			inner join Gen_empresa em on e.IdEmpresa=em.IdEmpresa 
			where T.EsBodega=1 and E.Debaja is null 
			and (@IdTipoEntidad is null or E.IdTipoEntidad=@IdTipoEntidad)
			order by E.Nombre;
		end
	end
	else if(@TipoBusqueda=4)
	begin
		if (@Cantidad!=0 and @IdUsuario is not null)
		begin
			select E.IdEntidad,Concat(E.Codigo,' (',em.Nombre,')') as Nombre  ,E.Codigo, e.IdTipoEntidad from Gen_Entidad E
			inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
			inner join Gen_empresa em on e.IdEmpresa=em.IdEmpresa 
			inner join Sis_UsuarioEntidades u on e.IdEntidad=u.IdEntidad 
			where 
			T.EsBodega=1   and
			E.Debaja is null 
			and E.IdTipoEntidad in (4,5,9,13,15) 
			and u.IdTipo=2
			and u.IdUsuario=@IdUsuario
		end
		else
		begin
			select E.IdEntidad,Concat(E.Codigo,' (',em.Nombre,')') as Nombre  ,E.Codigo, e.IdTipoEntidad from Gen_Entidad E
			inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
			inner join Gen_empresa em on e.IdEmpresa=em.IdEmpresa 
			where 
			T.EsBodega=1 
			and E.Debaja is null 
			and E.IdTipoEntidad in (4,5,9,13,15) 
			union 
			select E.IdEntidad,Concat(E.Codigo,' (',em.Nombre,')') as Nombre  ,E.Codigo, e.IdTipoEntidad from Gen_Entidad E
			inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
			inner join Gen_empresa em on e.IdEmpresa=em.IdEmpresa 
			where 	 e.identidad =  175 
		end
	end
	else if (@TipoBusqueda = 5)
	begin
		select E.IdEntidad,E.Codigo Nombre ,E.Codigo from Gen_Entidad E
		inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
		where  
		E.Debaja is null and e.IdEmpresa=@IdEmpresa and e.IdTipoBodega = 2
						and
		((@IncluirDepartamentos is null and T.EsBodega=1)
						or
		(@IncluirDepartamentos=1 and (T.EsBodega=1 or e.IdTipoEntidad=9)))
				order by E.Nombre;
	end
	else if (@TipoBusqueda = 6)
	begin
		select E.IdEntidad,E.Codigo Nombre ,E.Codigo from Gen_Entidad E
		inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
		where  
		E.Debaja is null and e.IdEmpresa=@IdEmpresa and e.IdTipoBodega = 1
						and
		((@IncluirDepartamentos is null and T.EsBodega=1)
						or
		(@IncluirDepartamentos=1 and (T.EsBodega=1 or e.IdTipoEntidad=9)))
				order by E.Nombre;
	end
	else if (@TipoBusqueda=1 or (@TipoBusqueda=2 and @Cantidad=0 and @IdUsuario is not null))/*Todas las Bodegas de una empresa especifica*/
	begin
		select E.IdEntidad,E.Codigo Nombre ,E.Codigo from Gen_Entidad E
		inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
		where  
		E.Debaja is null and e.IdEmpresa=@IdEmpresa
						and
		((@IncluirDepartamentos is null and T.EsBodega=1)
						or
		(@IncluirDepartamentos=1 and (T.EsBodega=1 or e.IdTipoEntidad=9)))
				order by E.Nombre;
	end
	else if (@TipoBusqueda = 7)
	begin 
		select b.IdEntidad, b.Codigo Nombre, b.Codigo from Gen_Entidad b
		where b.Debaja is null and b.IdTipoEntidad = 1 and b.IdEmpresa = 1;
	end
	else /*Solo las bodegas asignadas*/
	begin
		select E.IdEntidad,E.Codigo Nombre,E.Codigo from Gen_Entidad E
		inner join Gen_TipoEntidad T on E.IdTipoEntidad=T.IdTipoEntidad 
		inner join Sis_UsuarioEntidades u on e.IdEntidad=u.IdEntidad
		where E.Debaja is null 
		and (@IdTipoEntidad is null or E.IdTipoEntidad=@IdTipoEntidad)
		and u.IdUsuario=@IdUsuario
		and (@IdEmpresa		is null	or e.IdEmpresa		= @IdEmpresa )
		and u.IdTipo=2
					and
		((@IncluirDepartamentos is null and T.EsBodega=1)
						or
		(@IncluirDepartamentos=1 and (T.EsBodega=1 or e.IdTipoEntidad=9)))
	end
END;
GO

CREATE OR ALTER PROCEDURE dbo.Pos_BusquedaOpcion
	@TipoBusqueda		int = 0,
	@idarticulo				varchar(36)= null
	 ,@idopciontipo				varchar(36) = null
AS
BEGIN
	 if (@TipoBusqueda=1) 
	 begin
		select  
			ot.nombre OpcionTipo, 
			o.IdOpcionTipo
		from  Pos_Opcion o 
			inner join Gen_Articulo a on o.IdArticulo = a.AliasPos
			inner join Pos_OpcionTipo ot on o.IdOpcionTipo = ot.idopciontipo	 
		where o.IdArticuloPadre =  @idarticulo
			and o.Debaja is null
		group by ot.nombre, o.IdOpcionTipo
		order by ot.nombre asc;
	 end

	if (@TipoBusqueda=2) 
	begin
		select 
			o.IdOpcion, 
			a.IdArticulo, 
			a.Nombre, 
			a.AliasPos 
		from Pos_Opcion o 
			inner join Gen_Articulo a on o.IdArticulo = a.AliasPos
		where o.IdArticuloPadre = @idarticulo and o.IdOpcionTipo = @idopciontipo and o.Debaja is null
		order by a.Nombre asc;	
	  end
END;
GO

-- =============================================================================
-- Datos Semilla
-- =============================================================================

-- Empresa
INSERT INTO dbo.Gen_empresa (IdEmpresa, Nombre) VALUES (1, 'Xelapan');

-- Tipos de Entidad (1 a 21)
INSERT INTO dbo.Gen_TipoEntidad (IdTipoEntidad, Nombre, EsBodega) VALUES
(1, 'Bodega', 1),
(2, 'Proveedor', 0),
(3, 'Turno', 1),
(4, 'Tienda', 1),
(5, 'Cafeteria', 1),
(6, 'Punto Caliente', 1),
(7, 'Punto Frio', 1),
(8, 'Colaborador', 0),
(9, 'Departamento', 0),
(10, 'Cliente Interno', 0),
(11, 'Proveedor Cotizacion', 0),
(12, 'Cliente Eventos', 0),
(13, 'Departamento con bodega', 1),
(14, 'Cliente Institucional', 0),
(15, 'Unidad de Negocios', 1),
(16, 'Clientes POS', 0),
(17, 'Clientes', 0),
(18, 'Clientes Exentos', 0),
(19, 'Bodega Padre', 0),
(20, 'Entidad Tipo 20', 0),
(21, 'Area', 0);

-- Entidades / Bodegas
INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja, IdPadre) VALUES
(59, '111CAF', 'Cafeteria Esperanza', 5, 1, NULL, NULL, 70368),
(162, '111ESP', 'Panaderia Esperanza', 4, 1, NULL, NULL, 70368),
(269, '101CAF', 'Cafeteria Parque Central', 5, 1, NULL, NULL, NULL),
(70373, 'GTH', 'GTH', 13, 1, NULL, NULL, NULL),
(170, 'DIRECCION', 'DIRECCION', 9, 1, NULL, NULL, NULL),
(60, '112CAF', 'Cafeteria Eureka', 5, 1, NULL, '2023-11-07 10:43:45', NULL),
(99920, 'E20', 'Entidad Tipo 20', 20, 1, NULL, NULL, NULL),
(98001, '7499', 'Responsable Alta', 8, 1, NULL, NULL, NULL),
(98002, '7500', 'Responsable Baja', 8, 1, NULL, '2023-11-07 10:43:45', NULL),
(98003, '7501', 'Entidad Otro Tipo', 17, 1, NULL, NULL, NULL),
(98004, '7600', 'Responsable Repetido A', 8, 1, NULL, NULL, NULL),
(98005, '7600', 'Responsable Repetido B', 8, 1, NULL, NULL, NULL),
(98006, '2987654321012', 'Colaborador Con DPI', 10, 1, NULL, NULL, NULL),
(98007, 'EMP48217', 'Responsable Privacidad', 8, 1, NULL, NULL, NULL);

INSERT INTO dbo.Gen_CategoriaArticulo (IdCategoriaArticulo, Nombre, IdPadre, uuid, Debaja) VALUES
(54, 'Panaderia', 19, 'a39bce51-c489-11e2-a2ad-002719b373e4', NULL),
(106, 'Pan Pequeno', 54, 'd45037cc-dcdb-11e2-8598-002719b373e4', NULL);

-- Usuarios de prueba y asignación de bodegas
-- Usuario A: asignado a 59
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo) VALUES
('a1111111-1111-1111-1111-111111111111', 59, 2);

-- Usuario B: asignado a 269
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo) VALUES
('b2222222-2222-2222-2222-222222222222', 269, 2);

-- Revisores del destino (rol INV_ensamblePos.Validar en el token): uno con todas las entidades asignadas, uno solo con GTH
-- y uno solo con Cafetería Parque Central.
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo)
SELECT 'd4444444-4444-4444-4444-444444444444', IdEntidad, 2 FROM dbo.Gen_Entidad;
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo) VALUES
('e5555555-5555-5555-5555-555555555555', 70373, 2);
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo) VALUES
('a7777777-7777-7777-7777-777777777777', 269, 2);
INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo) VALUES
('f6666666-6666-6666-6666-666666666666', 170, 2);

-- Motivos (Inv_TipoMov)
INSERT INTO dbo.Inv_TipoMov (IdTipoMov, Nombre, Factor, Debaja) VALUES
(43, 'Consumo Personal', -1, NULL),
(46, 'Capacitaciones', -1, NULL),
(16, 'Promociones', -1, NULL),
(1116, 'Control de Calidad DEIN', -1, NULL),
(1129, 'Degustaciones', -1, NULL),
(44, 'Retirado', -1, '2015-06-01 10:30:33'),
(19, 'Traslado', 1, NULL),
(20, 'Traslado', -1, NULL);

-- Artículos Platos Fuertes y Opciones
INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, AliasPos, IdCategoriaArticulo, Costo, Precio, Debaja) VALUES
-- Platos fuertes
(15709, 'polloplancha', 'Pollo a la Plancha', '615529db-e0c5-485c-be10-6255c1baac75', 19, 0.00000, 38.50000, NULL),
(25523, 'ChuletaCerdSChamp', 'Chuleta Cerdo Salsa Champinon.', 'da8b87f4-aaec-45b6-a050-50122b6fadac', 19, 0.00000, 38.50000, NULL),
(6508, 'Cor', 'Cordon Bleu', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 19, 0.00000, 55.00000, NULL),
(80600, 'SinFormula', 'Platillo Sin Formula', '80600000-0000-0000-0000-000000000000', 19, 0.00000, 40.00000, NULL),
-- Opciones
(6469, '6469', 'Porcion ensalada mixta', 'a0b27b99-c491-11e2-a2ad-002719b373e4', NULL, 0.00000, 0.00000, NULL),
(6540, '6540', 'Arroz', 'a0b27d69-c491-11e2-a2ad-002719b373e4', NULL, 0.00000, 0.00000, NULL),
(6541, '6541', 'Pure de papa', 'a0b27ef3-c491-11e2-a2ad-002719b373e4', NULL, 0.00000, 0.00000, NULL),
(18817, '18817', 'Ensalada mixta', 'bac2ce31-a2a0-4a34-8013-0b2a6a9ac814', NULL, 0.00000, 0.00000, NULL),
(6584, '6584', 'Jamaica', '87e509a9-4a5e-11e4-aca1-5cd998f62b11', NULL, 0.00000, 0.00000, NULL),
(6608, '6608', 'Horchata', '87e50a11-4a5e-11e4-aca1-5cd998f62b11', NULL, 0.00000, 0.00000, NULL),
(9248, '9248', 'Jugo Pina', '053997f7-f5c1-4cd6-b1bf-db29fecae622', NULL, 0.00000, 0.00000, NULL),
(18182, '18182', 'Limonada cardamomo', 'a7901a95-e14f-4d58-b2db-62f3ed1ae0be', NULL, 0.00000, 0.00000, NULL),
(15393, '15393', 'Mango pos', '3207e5a3-cf42-4212-924c-35209c56b2e6', NULL, 0.00000, 0.00000, NULL),
(27949, '27949', 'Sabor Tamarindo', '93b56551-1f49-4a57-bb6d-55b04b931592', NULL, 0.00000, 0.00000, NULL),
(6545, '6545', 'Pan con ajo', '1174a739-b2e7-11e4-b772-5cd998f62b11', NULL, 0.00000, 0.00000, NULL),
(27738, '27738', 'Pan sin mantequilla', '7a012db7-354b-4e25-9609-03fc9bffa6ea', NULL, 0.00000, 0.00000, NULL),
(27739, '27739', 'Pan con mantequilla', '767064f4-348e-4605-8063-abbbe710a7ef', NULL, 0.00000, 0.00000, NULL),
(80601, '80601', 'Pan baguette', '80601000-0000-0000-0000-000000000001', NULL, 0.00000, 0.00000, NULL),
(80602, '80602', 'Sopa de tomate', '80602000-0000-0000-0000-000000000002', NULL, 0.00000, 0.00000, NULL),
(80603, '80603', 'Sopa de pollo', '80603000-0000-0000-0000-000000000003', NULL, 0.00000, 0.00000, NULL),
(80604, '80604', 'Crema de verduras', '80604000-0000-0000-0000-000000000004', NULL, 0.00000, 0.00000, NULL);

-- Fórmulas autorizadas (IdEstado = 4)
INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja) VALUES
(15709, 4, NULL),
(25523, 4, NULL),
(6508, 4, NULL);
-- Nota: 80600 no tiene fórmula en Pro_Formulacion

-- Tipos de Opción (Pos_OpcionTipo)
INSERT INTO dbo.Pos_OpcionTipo (idopciontipo, nombre, debaja) VALUES
('507f0241-5b99-11e3-871b-94de8058637a', 'Guarnicion 1', NULL),
('ad918a1b-c488-11e2-a2ad-002719b373e4', 'Guarnicion 2', NULL),
('dd1391bb-c488-11e2-a2ad-002719b373e4', 'Bebida', NULL),
('eb1e3724-c488-11e2-a2ad-002719b373e4', 'Pan', NULL),
('d127dff6-c488-11e2-a2ad-002719b373e4', 'Sopa', NULL),
('91ae143f-71ee-44ba-9192-8ba1a86c0e93', '10 Guarnicion 1', NULL),
('1d3027f3-ca49-4eaa-92b1-2c01c8702e58', '11 Guarnicion 2', NULL),
('4415f38f-e5cb-467c-bd94-623a25d336be', '03 Bebida Fria grande', NULL),
('32a3d2a0-8237-4161-be25-5cf235e0c457', '14 Opcion pan', NULL),
('45ba433e-f259-4a39-95ff-d6eafb313cea', '16 Pan con/sin mantequilla', NULL);

-- Opciones (Pos_Opcion)
-- Pollo (15709, AliasPos 615529db-e0c5-485c-be10-6255c1baac75)
-- Tipos: Guarnicion 1 (507f0241-...), Bebida (dd1391bb-...), 16 Pan (45ba433e-...)
INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
('O1-1', '615529db-e0c5-485c-be10-6255c1baac75', '507f0241-5b99-11e3-871b-94de8058637a', 'a0b27b99-c491-11e2-a2ad-002719b373e4', NULL), -- 6469
('O1-2', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '87e509a9-4a5e-11e4-aca1-5cd998f62b11', NULL), -- 6584
('O1-3', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '87e50a11-4a5e-11e4-aca1-5cd998f62b11', NULL), -- 6608
('O1-4', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '053997f7-f5c1-4cd6-b1bf-db29fecae622', NULL), -- 9248
('O1-5', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', 'a7901a95-e14f-4d58-b2db-62f3ed1ae0be', NULL), -- 18182
('O1-6', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '3207e5a3-cf42-4212-924c-35209c56b2e6', NULL), -- 15393
('O1-7', '615529db-e0c5-485c-be10-6255c1baac75', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '93b56551-1f49-4a57-bb6d-55b04b931592', NULL), -- 27949
('O1-8', '615529db-e0c5-485c-be10-6255c1baac75', '45ba433e-f259-4a39-95ff-d6eafb313cea', '1174a739-b2e7-11e4-b772-5cd998f62b11', NULL), -- 6545
('O1-9', '615529db-e0c5-485c-be10-6255c1baac75', '45ba433e-f259-4a39-95ff-d6eafb313cea', '7a012db7-354b-4e25-9609-03fc9bffa6ea', NULL), -- 27738
('O1-10', '615529db-e0c5-485c-be10-6255c1baac75', '45ba433e-f259-4a39-95ff-d6eafb313cea', '767064f4-348e-4605-8063-abbbe710a7ef', NULL); -- 27739

-- Chuleta (25523, AliasPos da8b87f4-aaec-45b6-a050-50122b6fadac)
-- Tipos: 10 Guarnicion 1 (91ae143f-...), 11 Guarnicion 2 (1d3027f3-...), 03 Bebida Fria (4415f38f-...), 14 Opcion pan (32a3d2a0-...), 16 Pan (45ba433e-...)
INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
('O2-1', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '91ae143f-71ee-44ba-9192-8ba1a86c0e93', 'a0b27d69-c491-11e2-a2ad-002719b373e4', NULL), -- 6540
('O2-2', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '1d3027f3-ca49-4eaa-92b1-2c01c8702e58', 'bac2ce31-a2a0-4a34-8013-0b2a6a9ac814', NULL), -- 18817
('O2-3', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '4415f38f-e5cb-467c-bd94-623a25d336be', '87e509a9-4a5e-11e4-aca1-5cd998f62b11', NULL), -- 6584
('O2-4', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '4415f38f-e5cb-467c-bd94-623a25d336be', '053997f7-f5c1-4cd6-b1bf-db29fecae622', NULL), -- 9248
('O2-5', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '4415f38f-e5cb-467c-bd94-623a25d336be', 'a7901a95-e14f-4d58-b2db-62f3ed1ae0be', NULL), -- 18182
('O2-6', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '4415f38f-e5cb-467c-bd94-623a25d336be', '3207e5a3-cf42-4212-924c-35209c56b2e6', NULL), -- 15393
('O2-7', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '4415f38f-e5cb-467c-bd94-623a25d336be', '93b56551-1f49-4a57-bb6d-55b04b931592', NULL), -- 27949
('O2-8', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '32a3d2a0-8237-4161-be25-5cf235e0c457', '1174a739-b2e7-11e4-b772-5cd998f62b11', NULL), -- 6545
('O2-9', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '32a3d2a0-8237-4161-be25-5cf235e0c457', '767064f4-348e-4605-8063-abbbe710a7ef', NULL), -- 27739
('O2-10', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '32a3d2a0-8237-4161-be25-5cf235e0c457', '7a012db7-354b-4e25-9609-03fc9bffa6ea', NULL), -- 27738
('O2-11', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '45ba433e-f259-4a39-95ff-d6eafb313cea', '767064f4-348e-4605-8063-abbbe710a7ef', NULL), -- 27739
('O2-12', 'da8b87f4-aaec-45b6-a050-50122b6fadac', '45ba433e-f259-4a39-95ff-d6eafb313cea', '7a012db7-354b-4e25-9609-03fc9bffa6ea', NULL); -- 27738

-- Cordon Bleu (6508, AliasPos f60926c6-c48a-11e2-a2ad-002719b373e4)
-- Tipos: Guarnicion 1 (507f0241-...), Guarnicion 2 (ad918a1b-...), Bebida (dd1391bb-...), 16 Pan (45ba433e-...), Pan (eb1e3724-...), Sopa (d127dff6-...)
INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
('O3-1', 'f60926c6-c48a-11e2-a2ad-002719b373e4', '507f0241-5b99-11e3-871b-94de8058637a', 'a0b27d69-c491-11e2-a2ad-002719b373e4', NULL), -- 6540
('O3-2', 'f60926c6-c48a-11e2-a2ad-002719b373e4', '507f0241-5b99-11e3-871b-94de8058637a', 'a0b27ef3-c491-11e2-a2ad-002719b373e4', NULL), -- 6541
('O3-3', 'f60926c6-c48a-11e2-a2ad-002719b373e4', '507f0241-5b99-11e3-871b-94de8058637a', 'a0b27b99-c491-11e2-a2ad-002719b373e4', NULL), -- 6469
('O3-4', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'ad918a1b-c488-11e2-a2ad-002719b373e4', 'a0b27d69-c491-11e2-a2ad-002719b373e4', NULL), -- 6540
('O3-5', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'ad918a1b-c488-11e2-a2ad-002719b373e4', 'a0b27ef3-c491-11e2-a2ad-002719b373e4', NULL), -- 6541
('O3-6', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'ad918a1b-c488-11e2-a2ad-002719b373e4', 'a0b27b99-c491-11e2-a2ad-002719b373e4', NULL), -- 6469
('O3-7', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '87e509a9-4a5e-11e4-aca1-5cd998f62b11', NULL), -- 6584
('O3-8', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'dd1391bb-c488-11e2-a2ad-002719b373e4', 'a7901a95-e14f-4d58-b2db-62f3ed1ae0be', NULL), -- 18182
('O3-9', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '3207e5a3-cf42-4212-924c-35209c56b2e6', NULL), -- 15393
('O3-10', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '93b56551-1f49-4a57-bb6d-55b04b931592', NULL), -- 27949
('O3-11', 'f60926c6-c48a-11e2-a2ad-002719b373e4', '45ba433e-f259-4a39-95ff-d6eafb313cea', '767064f4-348e-4605-8063-abbbe710a7ef', NULL), -- 27739
('O3-12', 'f60926c6-c48a-11e2-a2ad-002719b373e4', '45ba433e-f259-4a39-95ff-d6eafb313cea', '7a012db7-354b-4e25-9609-03fc9bffa6ea', NULL), -- 27738
('O3-13', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'eb1e3724-c488-11e2-a2ad-002719b373e4', '1174a739-b2e7-11e4-b772-5cd998f62b11', NULL), -- 6545
('O3-14', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'eb1e3724-c488-11e2-a2ad-002719b373e4', '80601000-0000-0000-0000-000000000001', NULL), -- 80601
('O3-15', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'd127dff6-c488-11e2-a2ad-002719b373e4', '80602000-0000-0000-0000-000000000002', NULL), -- 80602
('O3-16', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'd127dff6-c488-11e2-a2ad-002719b373e4', '80603000-0000-0000-0000-000000000003', NULL), -- 80603
('O3-17', 'f60926c6-c48a-11e2-a2ad-002719b373e4', 'd127dff6-c488-11e2-a2ad-002719b373e4', '80604000-0000-0000-0000-000000000004', NULL); -- 80604

-- Opción desactivada para pruebas (debaja no null)
INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
('O-BAJA-1', '615529db-e0c5-485c-be10-6255c1baac75', 'eb1e3724-c488-11e2-a2ad-002719b373e4', '3320206b-b2e7-11e4-b772-5cd998f62b11', '2025-11-24 15:37:15');
