/*
================================================================================
  InsurMaster - SCRIPT COMPLETO: base, migraciones y datos de demo
================================================================================
  Se corre una sola vez y la base queda lista para usar. No hay que completar nada.

    SSMS / Visual Studio: abrirlo conectado a la instancia y ejecutar.
    Consola:  sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i InsurMaster_COMPLETO.sql

  Despues: abrir CotizadorSeguros.sln y ejecutar la aplicacion.

  !! SI LA BASE CotizadorSeguros YA EXISTE, LA BORRA Y LA RECREA. Antes le hace un
     backup; la ruta se muestra al correrlo. Si el backup falla, no borra nada.
  !! Es para DESARROLLO Y DEMO, no para produccion: se niega a correr si la base
     existente tiene el usuario insurmaster_app o si el motor es Azure SQL Edge.

  Incluye: CotizadorSeguros_DDL.sql (ya trae lo de 004, 005 y 006), el CHECK de
  TipoEndoso (008), los CHECK de Poliza y Cotizacion (017), la columna
  DebeCambiarClave (018), el snapshot (007) y los mismos datos que carga la
  aplicacion en su primer arranque (DatosSemilla). No incluye el usuario insurmaster_app (007) ni los
  trabajos de backup (003), que son del servidor.

  Las fechas de la demo son relativas al dia en que se corre. Los datos se cifran con
  la clave de esta base y los digitos verificadores se calculan aca, con las mismas
  formulas que VerificadorIntegridad y DigitoVerificadorFila: si cambian esas formulas,
  el esquema o la semilla, hay que volver a generar este archivo.

  Requiere SQL Server 2019 o posterior (tambien Express y LocalDB).
================================================================================
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE master;
GO

-- =============================================================================
-- 0. CONTROLES, BACKUP Y BORRADO DE LA BASE ANTERIOR
-- =============================================================================
IF CONVERT(INT, SERVERPROPERTY('ProductMajorVersion')) < 15 OR CONVERT(INT, SERVERPROPERTY('EngineEdition')) = 9
BEGIN
    RAISERROR('Este script es para SQL Server 2019 o posterior, de desarrollo. No se hizo nada.', 16, 1);
    SET NOEXEC ON;
END
GO
IF DB_ID('CotizadorSeguros') IS NOT NULL
BEGIN
    DECLARE @EsServidor INT = 0, @Seguir BIT = 1;
    DECLARE @Destino NVARCHAR(500), @Error NVARCHAR(2000);
    BEGIN TRY
        EXEC sp_executesql N'SELECT @n = COUNT(*) FROM CotizadorSeguros.sys.database_principals WHERE name = ''insurmaster_app''',
             N'@n INT OUTPUT', @n = @EsServidor OUTPUT;
        IF @EsServidor > 0
            RAISERROR('La base tiene el usuario insurmaster_app: parece la de un servidor.', 16, 1);

        SET @Destino = COALESCE(CONVERT(NVARCHAR(400), SERVERPROPERTY('InstanceDefaultBackupPath')),
                                CONVERT(NVARCHAR(400), SERVERPROPERTY('InstanceDefaultDataPath')));
        IF RIGHT(@Destino, 1) NOT IN ('\', '/') SET @Destino += CASE WHEN @Destino LIKE '/%' THEN '/' ELSE '\' END;
        SET @Destino += 'CotizadorSeguros_antes_de_recrear_' + FORMAT(GETDATE(), 'yyyyMMdd_HHmmss') + '.bak';
        BACKUP DATABASE CotizadorSeguros TO DISK = @Destino WITH COPY_ONLY, CHECKSUM, STATS = 100;
        PRINT 'Backup de la base anterior: ' + @Destino;

        ALTER DATABASE CotizadorSeguros SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
        DROP DATABASE CotizadorSeguros;
    END TRY
    BEGIN CATCH
        SET @Error = ERROR_MESSAGE();
        SET @Seguir = 0;
        IF DB_ID('CotizadorSeguros') IS NOT NULL
            AND (SELECT user_access FROM sys.databases WHERE name = 'CotizadorSeguros') = 1
            ALTER DATABASE CotizadorSeguros SET MULTI_USER;
        RAISERROR('No se recreo la base; la anterior quedo como estaba. Motivo: %s', 16, 1, @Error);
    END CATCH
    IF @Seguir = 0 SET NOEXEC ON;
END
GO

-- =============================================================================
-- ESQUEMA (CotizadorSeguros_DDL.sql)
-- =============================================================================
CREATE DATABASE CotizadorSeguros;
GO
IF DB_ID('CotizadorSeguros') IS NULL
BEGIN
    RAISERROR('No se pudo crear la base. No se hizo nada mas.', 16, 1);
    SET NOEXEC ON;
END
GO

-- La verificacion de integridad lee cada tabla en una transaccion SNAPSHOT: una foto
-- consistente que no bloquea a las escrituras (DAL_DigitoVerificador.ListarFilas).
ALTER DATABASE CotizadorSeguros SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

USE CotizadorSeguros;
GO

-- ============================================================================
-- Cifrado de columnas: jerarquia de claves de SQL Server
--   Service Master Key (instancia)
--     -> Database Master Key   (protegida por password y por la SMK)
--       -> Certificado CertInsurMaster
--         -> Clave simetrica ClaveInsurMaster (AES-256)
-- La app cifra con ENCRYPTBYKEY y descifra con DECRYPTBYKEYAUTOCERT; ninguna
-- clave vive en el codigo. Como la DMK tambien queda protegida por la SMK, el
-- motor la abre solo y los datos se pueden descifrar con una consulta SQL (ver
-- VW_ClienteCompleto). El password de la DMK solo hace falta para
-- restaurar la base en OTRA instancia (OPEN MASTER KEY ... + ADD ENCRYPTION BY
-- SERVICE MASTER KEY). Se genera al azar en cada corrida y se muestra al final.
-- ============================================================================
DECLARE @ClaveMaestra NVARCHAR(100) = CONVERT(NVARCHAR(100), CRYPT_GEN_RANDOM(20), 2) + N'aA1!';
EXEC (N'CREATE MASTER KEY ENCRYPTION BY PASSWORD = ''' + @ClaveMaestra + N''';');
IF OBJECT_ID('tempdb..#ClaveMaestra') IS NOT NULL DROP TABLE #ClaveMaestra;
SELECT @ClaveMaestra AS Valor INTO #ClaveMaestra;
CREATE CERTIFICATE CertInsurMaster WITH SUBJECT = 'InsurMaster - cifrado de columnas';
CREATE SYMMETRIC KEY ClaveInsurMaster WITH ALGORITHM = AES_256
    ENCRYPTION BY CERTIFICATE CertInsurMaster;
GO

-- Hash del DNI para buscar y garantizar unicidad sobre un dato cifrado (el cifrado no
-- es determinista, no se puede indexar). Es SHA-256 de la FIRMA del DNI con la clave
-- privada del certificado: determinista, pero sin la clave privada no se puede
-- recalcular, asi que no permite averiguar un DNI probando los ~10^8 posibles.
CREATE FUNCTION dbo.fn_HashDni (@Dni NVARCHAR(50)) RETURNS VARBINARY(32) AS
BEGIN
    RETURN HASHBYTES('SHA2_256', SIGNBYCERT(CERT_ID('CertInsurMaster'), @Dni));
END
GO

-- Lo mismo para la IP de los intentos de login (IntentoLogin.IpHash, BloqueoIp.IpHash):
-- agrupar y buscar por IP sin guardarla en claro. Un SHA-256 comun de una IPv4 se
-- revierte probando las 2^32 posibles; firmada con el certificado, no. El prefijo la
-- separa del hash de un DNI.
CREATE FUNCTION dbo.fn_HashIp (@Ip NVARCHAR(64)) RETURNS VARBINARY(32) AS
BEGIN
    RETURN HASHBYTES('SHA2_256', SIGNBYCERT(CERT_ID('CertInsurMaster'), N'IP:' + LOWER(@Ip)));
END
GO


-- =============================================================================
-- 1. SEGURIDAD - Usuario y Composite (Patente/Familia)
-- =============================================================================

CREATE TABLE Usuario (
    Id                 INT             IDENTITY(1,1) NOT NULL,
    NombreUsuario      NVARCHAR(50)    NOT NULL,
    Email              VARBINARY(MAX)  NULL,      -- cifrado (ENCRYPTBYKEY)
    PasswordHash       NVARCHAR(200)   NOT NULL,
    Bloqueado          BIT             NOT NULL CONSTRAINT DF_Usuario_Bloqueado DEFAULT 0,
    BloqueoManual      BIT             NOT NULL CONSTRAINT DF_Usuario_BloqueoManual DEFAULT 0,  -- bloqueo del webmaster (no vence solo)
    IntentosFallidos   INT             NOT NULL CONSTRAINT DF_Usuario_IntentosFallidos DEFAULT 0,
    UltimoAcceso       DATETIME        NULL,
    FechaCreacion      DATETIME        NOT NULL CONSTRAINT DF_Usuario_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion  DATETIME        NULL,
    CreadoPor          INT             NULL,
    ModificadoPor      INT             NULL,
    Activo             BIT             NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT 1,
    DVH                NVARCHAR(64)    NULL,
    DebeCambiarClave   BIT             NOT NULL CONSTRAINT DF_Usuario_DebeCambiarClave DEFAULT 0,  -- A-01: cambiar la contrasena en el proximo ingreso
    CONSTRAINT PK_Usuario PRIMARY KEY (Id),
    CONSTRAINT UQ_Usuario_NombreUsuario UNIQUE (NombreUsuario)
);

ALTER TABLE Usuario ADD CONSTRAINT FK_Usuario_CreadoPor       FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id);
ALTER TABLE Usuario ADD CONSTRAINT FK_Usuario_ModificadoPor   FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id);

-- Arbol de seguridad (patron Composite): un Componente es una Patente (hoja,
-- un permiso concreto identificado por Codigo) o una Familia (compuesto, agrupa
-- patentes y otras familias). El Usuario se cuelga de cualquiera de los dos.
CREATE TABLE Componente (
    Id                 INT             IDENTITY(1,1) NOT NULL,
    Nombre             NVARCHAR(100)   NOT NULL,
    TipoComponente     NVARCHAR(20)    NOT NULL,
    Codigo             NVARCHAR(50)    NULL,
    EsSistema          BIT             NOT NULL CONSTRAINT DF_Componente_EsSistema DEFAULT 0,
    FechaCreacion      DATETIME        NOT NULL CONSTRAINT DF_Componente_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion  DATETIME        NULL,
    CreadoPor          INT             NULL,
    ModificadoPor      INT             NULL,
    Activo             BIT             NOT NULL CONSTRAINT DF_Componente_Activo DEFAULT 1,
    DVH                NVARCHAR(64)    NULL,
    CONSTRAINT PK_Componente PRIMARY KEY (Id),
    CONSTRAINT FK_Componente_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Componente_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_Componente_TipoComponente CHECK (TipoComponente IN ('Patente', 'Familia'))
);

CREATE UNIQUE INDEX UX_Componente_Codigo ON Componente(Codigo) WHERE Codigo IS NOT NULL;

-- Aristas del arbol. Llevan DVH propio: sin el, un INSERT directo alcanzaria
-- para regalarse permisos sin que el verificador de integridad lo detecte.
CREATE TABLE FamiliaHijo (
    FamiliaId          INT             NOT NULL,
    HijoId             INT             NOT NULL,
    DVH                NVARCHAR(64)    NULL,
    CONSTRAINT PK_FamiliaHijo PRIMARY KEY (FamiliaId, HijoId),
    CONSTRAINT FK_FamiliaHijo_Familia FOREIGN KEY (FamiliaId) REFERENCES Componente(Id),
    CONSTRAINT FK_FamiliaHijo_Hijo    FOREIGN KEY (HijoId)    REFERENCES Componente(Id)
);

CREATE TABLE UsuarioComponente (
    UsuarioId          INT             NOT NULL,
    ComponenteId       INT             NOT NULL,
    DVH                NVARCHAR(64)    NULL,
    CONSTRAINT PK_UsuarioComponente PRIMARY KEY (UsuarioId, ComponenteId),
    CONSTRAINT FK_UsuarioComponente_Usuario    FOREIGN KEY (UsuarioId)    REFERENCES Usuario(Id),
    CONSTRAINT FK_UsuarioComponente_Componente FOREIGN KEY (ComponenteId) REFERENCES Componente(Id)
);

-- =============================================================================
-- 2. CATALOGOS
-- =============================================================================

CREATE TABLE Producto (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Nombre              NVARCHAR(100)   NOT NULL,
    TipoSeguro          NVARCHAR(30)    NOT NULL,
    PrimaBase           DECIMAL(18,2)   NOT NULL,
    EdadMinima          INT             NOT NULL CONSTRAINT DF_Producto_EdadMinima       DEFAULT 18,
    EdadMaxima          INT             NOT NULL CONSTRAINT DF_Producto_EdadMaxima       DEFAULT 75,
    AnioMinimoVehiculo  INT             NOT NULL CONSTRAINT DF_Producto_AnioMinVehiculo DEFAULT 1990,
    Descripcion         VARBINARY(MAX)  NULL,      -- cifrado
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Producto_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    Activo              BIT             NOT NULL CONSTRAINT DF_Producto_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Producto PRIMARY KEY (Id),
    CONSTRAINT UQ_Producto_Nombre UNIQUE (Nombre),
    CONSTRAINT FK_Producto_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Producto_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_Producto_PrimaBase CHECK (PrimaBase > 0),
    CONSTRAINT CK_Producto_Edad      CHECK (EdadMinima >= 0 AND EdadMaxima > EdadMinima)
);

CREATE TABLE TipoCobertura (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Nombre              NVARCHAR(100)   NOT NULL,
    Tipo                INT             NOT NULL,
    PorcentajePrima     DECIMAL(5,2)    NOT NULL CONSTRAINT DF_TipoCob_Porcentaje DEFAULT 0,
    MontoFijo           DECIMAL(18,2)   NULL,
    Franquicia          DECIMAL(18,2)   NULL,
    LimiteCobertura     DECIMAL(18,2)   NULL,
    SumaAsegurada       DECIMAL(18,2)   NOT NULL CONSTRAINT DF_TipoCob_SumaAseg DEFAULT 0,
    PrimaBase           DECIMAL(18,2)   NOT NULL CONSTRAINT DF_TipoCob_PrimaBase DEFAULT 0,
    Descripcion         VARBINARY(MAX)  NULL,      -- cifrado
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_TipoCob_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    Activo              BIT             NOT NULL CONSTRAINT DF_TipoCob_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_TipoCobertura PRIMARY KEY (Id),
    CONSTRAINT UQ_TipoCobertura_Nombre UNIQUE (Nombre),
    CONSTRAINT FK_TipoCobertura_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_TipoCobertura_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
);

CREATE TABLE FactorRiesgo (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Tipo                INT             NOT NULL,
    Clave               NVARCHAR(50)    NOT NULL,
    Multiplicador       DECIMAL(10,4)   NOT NULL,
    Descripcion         VARBINARY(MAX)  NULL,      -- cifrado
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_FactorRiesgo_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    Activo              BIT             NOT NULL CONSTRAINT DF_FactorRiesgo_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_FactorRiesgo PRIMARY KEY (Id),
    CONSTRAINT UQ_FactorRiesgo_TipoClave UNIQUE (Tipo, Clave),
    CONSTRAINT FK_FactorRiesgo_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_FactorRiesgo_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_FactorRiesgo_Multiplicador CHECK (Multiplicador > 0)
);

CREATE TABLE Descuento (
    Id                    INT             IDENTITY(1,1) NOT NULL,
    Codigo                NVARCHAR(50)    NOT NULL,
    Nombre                NVARCHAR(100)   NOT NULL,
    Tipo                  NVARCHAR(20)    NOT NULL,
    Valor                 DECIMAL(18,2)   NOT NULL,
    ValorExtra            DECIMAL(18,2)   NULL,
    MontoMinimo           DECIMAL(18,2)   NULL,
    FechaInicioVigencia   DATE            NULL,
    FechaFinVigencia      DATE            NULL,
    RequiereAprobacion    BIT             NOT NULL CONSTRAINT DF_Descuento_RequiereAprobacion DEFAULT 0,
    Descripcion           VARBINARY(MAX)  NULL,    -- cifrado
    FechaCreacion         DATETIME        NOT NULL CONSTRAINT DF_Descuento_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion     DATETIME        NULL,
    CreadoPor             INT             NULL,
    ModificadoPor         INT             NULL,
    Activo                BIT             NOT NULL CONSTRAINT DF_Descuento_Activo DEFAULT 1,
    DVH                   NVARCHAR(64)    NULL,
    CONSTRAINT PK_Descuento PRIMARY KEY (Id),
    CONSTRAINT UQ_Descuento_Codigo UNIQUE (Codigo),
    CONSTRAINT FK_Descuento_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Descuento_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_Descuento_Tipo CHECK (Tipo IN ('PORCENTAJE', 'MONTO_FIJO', 'ESCALONADO'))
);

-- =============================================================================
-- 3. CLIENTES Y VEHICULOS
-- =============================================================================

CREATE TABLE Cliente (
    Id                          INT             IDENTITY(1,1) NOT NULL,
    -- Datos sensibles cifrados en el motor con ClaveInsurMaster (ENCRYPTBYKEY). El
    -- cifrado no es determinista: la busqueda y la unicidad del DNI van por DniHash
    -- (dbo.fn_HashDni), con indice UNIQUE.
    Dni                         VARBINARY(MAX)  NOT NULL,  -- cifrado
    DniHash                     VARBINARY(32)   NOT NULL,  -- dbo.fn_HashDni(Dni)
    Nombre                      VARBINARY(MAX)  NOT NULL,  -- cifrado
    Apellido                    VARBINARY(MAX)  NOT NULL,  -- cifrado
    FechaNacimiento             DATE            NOT NULL,
    Email                       VARBINARY(MAX)  NULL,      -- cifrado
    Telefono                    VARBINARY(MAX)  NULL,      -- cifrado
    Direccion                   VARBINARY(MAX)  NULL,      -- cifrado
    CodigoPostal                VARBINARY(MAX)  NULL,      -- cifrado
    AntecedentesNegativos       BIT             NOT NULL CONSTRAINT DF_Cliente_Antecedentes DEFAULT 0,
    Validado                    BIT             NOT NULL CONSTRAINT DF_Cliente_Validado DEFAULT 1,
    RequiereAprobacionEspecial  BIT             NOT NULL CONSTRAINT DF_Cliente_AprobacionEspecial DEFAULT 0,
    FechaCreacion               DATETIME        NOT NULL CONSTRAINT DF_Cliente_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion           DATETIME        NULL,
    CreadoPor                   INT             NULL,
    ModificadoPor               INT             NULL,
    Activo                      BIT             NOT NULL CONSTRAINT DF_Cliente_Activo DEFAULT 1,
    DVH                         NVARCHAR(64)    NULL,
    CONSTRAINT PK_Cliente PRIMARY KEY (Id),
    CONSTRAINT UQ_Cliente_DniHash UNIQUE (DniHash),
    CONSTRAINT FK_Cliente_CreadoPor    FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Cliente_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
);

-- Sin indice por (Apellido, Nombre): esas columnas estan cifradas, ordenar/filtrar por
-- su valor cifrado no aporta y el tamanio del cifrado excederia el limite de clave.

CREATE TABLE Vehiculo (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    ClienteId           INT             NOT NULL,
    Patente             NVARCHAR(10)    NOT NULL,
    Marca               NVARCHAR(50)    NOT NULL,
    Modelo              NVARCHAR(50)    NOT NULL,
    AnioFabricacion     INT             NOT NULL,
    NumeroMotor         VARBINARY(MAX)  NULL,      -- cifrado
    NumeroChasis        VARBINARY(MAX)  NULL,      -- cifrado
    TipoVehiculo        NVARCHAR(30)    NOT NULL CONSTRAINT DF_Vehiculo_Tipo DEFAULT 'SEDAN',
    ValorMercado        DECIMAL(18,2)   NULL,
    ValorAsegurado      DECIMAL(18,2)   NULL,
    Validado            BIT             NOT NULL CONSTRAINT DF_Vehiculo_Validado DEFAULT 1,
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Vehiculo_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    Activo              BIT             NOT NULL CONSTRAINT DF_Vehiculo_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Vehiculo PRIMARY KEY (Id),
    CONSTRAINT UQ_Vehiculo_Patente UNIQUE (Patente),
    CONSTRAINT FK_Vehiculo_Cliente        FOREIGN KEY (ClienteId)     REFERENCES Cliente(Id),
    CONSTRAINT FK_Vehiculo_CreadoPor      FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Vehiculo_ModificadoPor  FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_Vehiculo_Anio CHECK (AnioFabricacion >= 1900 AND AnioFabricacion <= 2100)
);

CREATE INDEX IX_Vehiculo_Cliente ON Vehiculo(ClienteId) WHERE Activo = 1;

-- =============================================================================
-- 4. COTIZACIONES (con flota N:M y descuentos N:M)
-- =============================================================================

CREATE TABLE Cotizacion (
    Id                   INT             IDENTITY(1,1) NOT NULL,
    NumeroCotizacion     NVARCHAR(50)    NOT NULL,
    Fecha                DATETIME        NOT NULL CONSTRAINT DF_Cotizacion_Fecha DEFAULT GETDATE(),
    ClienteId            INT             NOT NULL,
    ProductoId           INT             NOT NULL,
    TipoCoberturaId      INT             NOT NULL,
    VigenciaMeses        INT             NOT NULL CONSTRAINT DF_Cotizacion_VigenciaMeses DEFAULT 12,
    VigenteHasta         DATE            NOT NULL,
    PrimaBase            DECIMAL(18,2)   NOT NULL,
    FactorClienteTotal   DECIMAL(10,4)   NOT NULL CONSTRAINT DF_Cotizacion_FactorCliente DEFAULT 1,
    MontoDescuentos      DECIMAL(18,2)   NOT NULL CONSTRAINT DF_Cotizacion_MontoDescuentos DEFAULT 0,
    PrimaFinal           DECIMAL(18,2)   NOT NULL,
    Estado               INT             NOT NULL CONSTRAINT DF_Cotizacion_Estado DEFAULT 1,
    FechaCreacion        DATETIME        NOT NULL CONSTRAINT DF_Cotizacion_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion    DATETIME        NULL,
    CreadoPor            INT             NULL,
    ModificadoPor        INT             NULL,
    Activo               BIT             NOT NULL CONSTRAINT DF_Cotizacion_Activo DEFAULT 1,
    DVH                  NVARCHAR(64)    NULL,
    CONSTRAINT PK_Cotizacion PRIMARY KEY (Id),
    CONSTRAINT UQ_Cotizacion_Numero UNIQUE (NumeroCotizacion),
    CONSTRAINT FK_Cotizacion_Cliente        FOREIGN KEY (ClienteId)       REFERENCES Cliente(Id),
    CONSTRAINT FK_Cotizacion_Producto       FOREIGN KEY (ProductoId)      REFERENCES Producto(Id),
    CONSTRAINT FK_Cotizacion_TipoCobertura  FOREIGN KEY (TipoCoberturaId) REFERENCES TipoCobertura(Id),
    CONSTRAINT FK_Cotizacion_CreadoPor      FOREIGN KEY (CreadoPor)       REFERENCES Usuario(Id),
    CONSTRAINT FK_Cotizacion_ModificadoPor  FOREIGN KEY (ModificadoPor)   REFERENCES Usuario(Id),
    -- A-08 (script 017 para las bases existentes).
    CONSTRAINT CK_Cotizacion_Estado CHECK (Estado BETWEEN 1 AND 4),
    CONSTRAINT CK_Cotizacion_VigenciaMeses CHECK (VigenciaMeses > 0),
    CONSTRAINT CK_Cotizacion_Montos CHECK (PrimaBase >= 0 AND MontoDescuentos >= 0 AND PrimaFinal >= 0 AND FactorClienteTotal > 0)
);

CREATE INDEX IX_Cotizacion_Cliente ON Cotizacion(ClienteId);
CREATE INDEX IX_Cotizacion_Estado  ON Cotizacion(Estado) WHERE Activo = 1;

CREATE TABLE CotizacionVehiculo (
    Id                      INT             IDENTITY(1,1) NOT NULL,
    CotizacionId            INT             NOT NULL,
    VehiculoId              INT             NOT NULL,
    PrimaVehiculo           DECIMAL(18,2)   NOT NULL,
    FactorAntiguedad        DECIMAL(10,4)   NOT NULL CONSTRAINT DF_CotVeh_FactorAntig DEFAULT 1,
    FactorTipoVehiculo      DECIMAL(10,4)   NOT NULL CONSTRAINT DF_CotVeh_FactorTipo  DEFAULT 1,
    FactorZona              DECIMAL(10,4)   NOT NULL CONSTRAINT DF_CotVeh_FactorZona  DEFAULT 1,
    FactorVehiculoTotal     DECIMAL(10,4)   NOT NULL CONSTRAINT DF_CotVeh_FactorTotal DEFAULT 1,
    DVH                     NVARCHAR(64)    NULL,
    CONSTRAINT PK_CotizacionVehiculo PRIMARY KEY (Id),
    CONSTRAINT UQ_CotizacionVehiculo UNIQUE (CotizacionId, VehiculoId),
    CONSTRAINT FK_CotizacionVehiculo_Cotizacion FOREIGN KEY (CotizacionId) REFERENCES Cotizacion(Id) ON DELETE CASCADE,
    CONSTRAINT FK_CotizacionVehiculo_Vehiculo   FOREIGN KEY (VehiculoId)   REFERENCES Vehiculo(Id)
);

CREATE TABLE CotizacionDescuento (
    Id              INT             IDENTITY(1,1) NOT NULL,
    CotizacionId    INT             NOT NULL,
    DescuentoId     INT             NOT NULL,
    MontoAplicado   DECIMAL(18,2)   NOT NULL,
    DVH             NVARCHAR(64)    NULL,
    CONSTRAINT PK_CotizacionDescuento PRIMARY KEY (Id),
    CONSTRAINT UQ_CotizacionDescuento UNIQUE (CotizacionId, DescuentoId),
    CONSTRAINT FK_CotizacionDescuento_Cotizacion FOREIGN KEY (CotizacionId) REFERENCES Cotizacion(Id) ON DELETE CASCADE,
    CONSTRAINT FK_CotizacionDescuento_Descuento  FOREIGN KEY (DescuentoId)  REFERENCES Descuento(Id)
);

CREATE TABLE FactorRiesgoCliente (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    CotizacionId        INT             NOT NULL,
    FactorEdad          DECIMAL(10,4)   NOT NULL CONSTRAINT DF_FRC_Edad DEFAULT 1,
    FactorAntecedentes  DECIMAL(10,4)   NOT NULL CONSTRAINT DF_FRC_Antecedentes DEFAULT 1,
    FactorHistorial     DECIMAL(10,4)   NOT NULL CONSTRAINT DF_FRC_Historial DEFAULT 1,
    FactorTotal         DECIMAL(10,4)   NOT NULL CONSTRAINT DF_FRC_Total DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_FactorRiesgoCliente PRIMARY KEY (Id),
    CONSTRAINT UQ_FactorRiesgoCliente_Cotizacion UNIQUE (CotizacionId),
    CONSTRAINT FK_FactorRiesgoCliente_Cotizacion FOREIGN KEY (CotizacionId) REFERENCES Cotizacion(Id) ON DELETE CASCADE
);

-- =============================================================================
-- 5. POLIZAS (con flota N:M y endosos)
-- =============================================================================

CREATE TABLE Poliza (
    Id                   INT             IDENTITY(1,1) NOT NULL,
    NumeroPoliza         NVARCHAR(50)    NOT NULL,
    CotizacionId         INT             NOT NULL,
    ClienteId            INT             NOT NULL,
    ProductoId           INT             NOT NULL,
    TipoCoberturaId      INT             NOT NULL,
    FechaInicio          DATE            NOT NULL,
    FechaFin             DATE            NOT NULL,
    Prima                DECIMAL(18,2)   NOT NULL,
    Estado               INT             NOT NULL CONSTRAINT DF_Poliza_Estado DEFAULT 1,
    FormaPago            NVARCHAR(20)    NOT NULL CONSTRAINT DF_Poliza_FormaPago DEFAULT 'CONTADO',
    EstadoPago           NVARCHAR(20)    NOT NULL CONSTRAINT DF_Poliza_EstadoPago DEFAULT 'PENDIENTE',
    FechaActivacion      DATETIME        NULL,
    FechaSuspension      DATETIME        NULL,
    FechaCancelacion     DATETIME        NULL,
    MotivoCancelacion    VARBINARY(MAX)  NULL,      -- cifrado
    FechaCreacion        DATETIME        NOT NULL CONSTRAINT DF_Poliza_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion    DATETIME        NULL,
    CreadoPor            INT             NULL,
    ModificadoPor        INT             NULL,
    Activo               BIT             NOT NULL CONSTRAINT DF_Poliza_Activo DEFAULT 1,
    DVH                  NVARCHAR(64)    NULL,
    CONSTRAINT PK_Poliza PRIMARY KEY (Id),
    CONSTRAINT UQ_Poliza_Numero UNIQUE (NumeroPoliza),
    CONSTRAINT FK_Poliza_Cotizacion     FOREIGN KEY (CotizacionId)    REFERENCES Cotizacion(Id),
    CONSTRAINT FK_Poliza_Cliente        FOREIGN KEY (ClienteId)       REFERENCES Cliente(Id),
    CONSTRAINT FK_Poliza_Producto       FOREIGN KEY (ProductoId)      REFERENCES Producto(Id),
    CONSTRAINT FK_Poliza_TipoCobertura  FOREIGN KEY (TipoCoberturaId) REFERENCES TipoCobertura(Id),
    CONSTRAINT FK_Poliza_CreadoPor      FOREIGN KEY (CreadoPor)       REFERENCES Usuario(Id),
    CONSTRAINT FK_Poliza_ModificadoPor  FOREIGN KEY (ModificadoPor)   REFERENCES Usuario(Id),
    -- A-08 y A-19 (script 017 para las bases existentes).
    CONSTRAINT CK_Poliza_Estado CHECK (Estado BETWEEN 1 AND 6),
    CONSTRAINT CK_Poliza_FormaPago CHECK (FormaPago IN (N'CONTADO', N'MENSUAL', N'TRIMESTRAL', N'SEMESTRAL', N'ANUAL')),
    CONSTRAINT CK_Poliza_EstadoPago CHECK (EstadoPago IN (N'PENDIENTE', N'AL_DIA', N'EN_MORA', N'PAGADA')),
    CONSTRAINT CK_Poliza_Prima CHECK (Prima >= 0),
    CONSTRAINT CK_Poliza_Fechas CHECK (FechaFin >= FechaInicio)
);

CREATE INDEX IX_Poliza_Estado   ON Poliza(Estado) WHERE Activo = 1;
CREATE INDEX IX_Poliza_Cliente  ON Poliza(ClienteId) WHERE Activo = 1;
CREATE INDEX IX_Poliza_Vigencia ON Poliza(FechaInicio, FechaFin);
-- Una cotizacion se emite una sola vez: respaldo en la base del control de
-- BO_Poliza.Emitir (antes un doble clic emitia dos polizas de la misma cotizacion).
CREATE UNIQUE INDEX UX_Poliza_Cotizacion ON Poliza(CotizacionId) WHERE Activo = 1;

CREATE TABLE PolizaVehiculo (
    Id              INT             IDENTITY(1,1) NOT NULL,
    PolizaId        INT             NOT NULL,
    VehiculoId      INT             NOT NULL,
    PrimaVehiculo   DECIMAL(18,2)   NOT NULL,
    FechaBaja       DATETIME        NULL,
    MotivoBaja      VARBINARY(MAX)  NULL,          -- cifrado
    DVH             NVARCHAR(64)    NULL,
    CONSTRAINT PK_PolizaVehiculo PRIMARY KEY (Id),
    CONSTRAINT UQ_PolizaVehiculo UNIQUE (PolizaId, VehiculoId),
    CONSTRAINT FK_PolizaVehiculo_Poliza   FOREIGN KEY (PolizaId)   REFERENCES Poliza(Id) ON DELETE CASCADE,
    CONSTRAINT FK_PolizaVehiculo_Vehiculo FOREIGN KEY (VehiculoId) REFERENCES Vehiculo(Id)
);

CREATE TABLE EndosoPoliza (
    Id                   INT             IDENTITY(1,1) NOT NULL,
    PolizaId             INT             NOT NULL,
    TipoEndoso           NVARCHAR(50)    NOT NULL,
    FechaEndoso          DATETIME        NOT NULL CONSTRAINT DF_Endoso_Fecha DEFAULT GETDATE(),
    EmitidoPor           INT             NULL,
    Motivo               VARBINARY(MAX)  NULL,      -- cifrado
    DatosAnteriores      NVARCHAR(MAX)   NULL,
    DatosNuevos          NVARCHAR(MAX)   NULL,
    Revertido            BIT             NOT NULL CONSTRAINT DF_Endoso_Revertido DEFAULT 0,
    FechaReversion       DATETIME        NULL,
    DVH                  NVARCHAR(64)    NULL,
    CONSTRAINT PK_EndosoPoliza PRIMARY KEY (Id),
    CONSTRAINT FK_EndosoPoliza_Poliza   FOREIGN KEY (PolizaId)    REFERENCES Poliza(Id),
    CONSTRAINT FK_EndosoPoliza_Usuario  FOREIGN KEY (EmitidoPor)  REFERENCES Usuario(Id)
);

CREATE INDEX IX_EndosoPoliza_Poliza ON EndosoPoliza(PolizaId, FechaEndoso DESC);

-- Versionado inmutable de polizas (append-only). Rev 0 = emision; 1,2,3... = endosos.
-- La tabla Poliza sigue siendo el "head" (estado actual); PolizaVersion es el historial.
CREATE TABLE PolizaVersion (
    Id                   INT             IDENTITY(1,1) NOT NULL,
    PolizaId             INT             NOT NULL,
    NumeroRevision       INT             NOT NULL,
    NumeroEndoso         NVARCHAR(50)    NULL,
    EndosoId             INT             NULL,
    TipoEndoso           NVARCHAR(50)    NOT NULL,
    FechaVigencia        DATE            NOT NULL,
    TipoCoberturaId      INT             NOT NULL,
    Prima                DECIMAL(18,2)   NOT NULL,
    PrimaAjuste          DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PolizaVersion_Ajuste DEFAULT 0,
    Estado               INT             NOT NULL,
    FechaInicio          DATE            NOT NULL,
    FechaFin             DATE            NOT NULL,
    SnapshotVehiculos    NVARCHAR(MAX)   NULL,
    Motivo               VARBINARY(MAX)  NULL,      -- cifrado
    EmitidoPor           INT             NULL,
    FechaCreacion        DATETIME        NOT NULL CONSTRAINT DF_PolizaVersion_FechaCreacion DEFAULT GETDATE(),
    DVH                  NVARCHAR(64)    NULL,
    CONSTRAINT PK_PolizaVersion PRIMARY KEY (Id),
    CONSTRAINT UQ_PolizaVersion_Rev UNIQUE (PolizaId, NumeroRevision),
    CONSTRAINT FK_PolizaVersion_Poliza        FOREIGN KEY (PolizaId)        REFERENCES Poliza(Id),
    CONSTRAINT FK_PolizaVersion_Endoso        FOREIGN KEY (EndosoId)        REFERENCES EndosoPoliza(Id),
    CONSTRAINT FK_PolizaVersion_TipoCobertura FOREIGN KEY (TipoCoberturaId) REFERENCES TipoCobertura(Id),
    CONSTRAINT FK_PolizaVersion_Usuario       FOREIGN KEY (EmitidoPor)      REFERENCES Usuario(Id)
);

CREATE INDEX IX_PolizaVersion_Poliza ON PolizaVersion(PolizaId, NumeroRevision);

-- =============================================================================
-- 6. AUDITORIA - EventoBitacora
-- =============================================================================

CREATE TABLE EventoBitacora (
    Id              INT             IDENTITY(1,1) NOT NULL,
    Fecha           DATETIME        NOT NULL CONSTRAINT DF_EventoBitacora_Fecha DEFAULT GETDATE(),
    UsuarioId       INT             NULL,
    NombreUsuario   NVARCHAR(50)    NULL,
    TipoEvento      NVARCHAR(40)    NOT NULL,
    Modulo          NVARCHAR(40)    NOT NULL,
    Descripcion     VARBINARY(MAX)  NOT NULL,      -- cifrado
    Severidad       NVARCHAR(20)    NOT NULL CONSTRAINT DF_EventoBitacora_Severidad DEFAULT 'Info',
    IpAddress       VARBINARY(MAX)  NULL,          -- cifrado
    DVH             NVARCHAR(64)    NULL,
    CONSTRAINT PK_EventoBitacora PRIMARY KEY (Id),
    CONSTRAINT FK_EventoBitacora_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),
    CONSTRAINT CK_EventoBitacora_Severidad CHECK (Severidad IN ('Info', 'Warning', 'Error', 'Critical'))
);

CREATE INDEX IX_EventoBitacora_Fecha   ON EventoBitacora(Fecha DESC);
CREATE INDEX IX_EventoBitacora_Usuario ON EventoBitacora(UsuarioId, Fecha DESC);
CREATE INDEX IX_EventoBitacora_Modulo  ON EventoBitacora(Modulo, Fecha DESC);

-- Intentos de inicio de sesion (RF-02), exitosos y fallidos. DVH generico.
-- Motivo: nombre del enum MotivoIntentoLogin (Entity/IntentoLogin.cs).
CREATE TABLE IntentoLogin (
    Id              INT             IDENTITY(1,1) NOT NULL,
    Fecha           DATETIME        NOT NULL CONSTRAINT DF_IntentoLogin_Fecha DEFAULT GETDATE(),
    NombreIngresado VARBINARY(MAX)  NULL,          -- cifrado: lo que se escribio como usuario
    UsuarioId       INT             NULL,          -- si el nombre es de un usuario
    Exitoso         BIT             NOT NULL,
    Motivo          NVARCHAR(30)    NOT NULL,
    NumeroIntento   INT             NULL,          -- en ContrasenaIncorrecta: 1, 2, 3...
    Ip              VARBINARY(MAX)  NULL,          -- cifrado
    IpHash          VARBINARY(32)   NULL,          -- dbo.fn_HashIp(Ip), para agrupar por IP
    DVH             NVARCHAR(64)    NULL,
    CONSTRAINT PK_IntentoLogin PRIMARY KEY (Id),
    CONSTRAINT FK_IntentoLogin_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),
    CONSTRAINT CK_IntentoLogin_Motivo CHECK (Motivo IN ('CredencialesVacias', 'UsuarioInexistente', 'UsuarioInactivo',
        'UsuarioBloqueado', 'ContrasenaIncorrecta', 'FilaAlterada', 'IntegridadComprometida', 'IpBloqueada', 'Exitoso',
        'CodigoDobleFactorIncorrecto'))
);

CREATE INDEX IX_IntentoLogin_Fecha   ON IntentoLogin(Fecha DESC);
CREATE INDEX IX_IntentoLogin_Usuario ON IntentoLogin(UsuarioId, Id);
CREATE INDEX IX_IntentoLogin_IpHash  ON IntentoLogin(IpHash, Fecha);

-- IP bloqueadas por actividad sospechosa (RF-03). DVH generico. Vigente mientras
-- Hasta > ahora; levantar un bloqueo adelanta Hasta y registra quien lo levanto.
CREATE TABLE BloqueoIp (
    Id              INT             IDENTITY(1,1) NOT NULL,
    IpHash          VARBINARY(32)   NOT NULL,      -- dbo.fn_HashIp(Ip)
    Ip              VARBINARY(MAX)  NULL,          -- cifrado, para mostrarla al webmaster
    Desde           DATETIME        NOT NULL,
    Hasta           DATETIME        NOT NULL,
    Motivo          NVARCHAR(200)   NOT NULL,
    LevantadoPor    INT             NULL,
    DVH             NVARCHAR(64)    NULL,
    CONSTRAINT PK_BloqueoIp PRIMARY KEY (Id),
    CONSTRAINT FK_BloqueoIp_Usuario FOREIGN KEY (LevantadoPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_BloqueoIp_Rango CHECK (Hasta >= Desde)
);

CREATE INDEX IX_BloqueoIp_IpHash ON BloqueoIp(IpHash, Hasta);

-- Respuestas del asistente de ayuda (RF-04). DVH generico. Pregunta y Respuesta son
-- claves de traduccion (CHATBOT_P_* / CHATBOT_R_*): el texto esta en cada idioma.
CREATE TABLE ChatbotRespuesta (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    PalabrasClave       NVARCHAR(400)   NOT NULL,      -- separadas por coma, normalizadas
    Pregunta            NVARCHAR(100)   NOT NULL,      -- clave de traduccion
    Respuesta           NVARCHAR(100)   NOT NULL,      -- clave de traduccion
    PatenteRequerida    NVARCHAR(50)    NULL,          -- Componente.Codigo; NULL = cualquier usuario
    Activo              BIT             NOT NULL CONSTRAINT DF_ChatbotRespuesta_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_ChatbotRespuesta PRIMARY KEY (Id),
    CONSTRAINT UQ_ChatbotRespuesta_Pregunta UNIQUE (Pregunta)
);

-- Incidencias (RF-06). DVH generico. Las abre el sistema (integridad, IP
-- bloqueada, inyeccion, restore, error no controlado) o las reporta un usuario.
-- Titulo es una clave de traduccion; Descripcion va cifrada.
CREATE TABLE Incidencia (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Numero              NVARCHAR(20)    NOT NULL,      -- INC-yyyyMMdd-nnn
    Tipo                NVARCHAR(20)    NOT NULL,      -- Seguridad, Integridad, Funcional, Disponibilidad
    Origen              NVARCHAR(20)    NOT NULL,      -- Automatica, ReportadaPorUsuario
    Fuente              NVARCHAR(40)    NOT NULL,      -- que la disparo (agrupa las repetidas)
    Severidad           NVARCHAR(20)    NOT NULL,      -- escala de la bitacora
    Estado              NVARCHAR(20)    NOT NULL,      -- Abierta, EnAnalisis, Resuelta, Cerrada
    Titulo              NVARCHAR(100)   NOT NULL,
    Descripcion         VARBINARY(MAX)  NULL,          -- cifrado
    ReportadaPor        INT             NULL,
    AsignadaA           INT             NULL,
    FechaDeteccion      DATETIME        NOT NULL,
    FechaUltimoEvento   DATETIME        NOT NULL,
    Ocurrencias         INT             NOT NULL CONSTRAINT DF_Incidencia_Ocurrencias DEFAULT 1,
    FechaResolucion     DATETIME        NULL,
    FechaCierre         DATETIME        NULL,
    AccionesTomadas     NVARCHAR(1000)  NULL,
    EventoBitacoraId    INT             NULL,          -- evento que la abrio (sin FK: la bitacora se verifica aparte)
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Incidencia PRIMARY KEY (Id),
    CONSTRAINT UQ_Incidencia_Numero UNIQUE (Numero),
    CONSTRAINT FK_Incidencia_ReportadaPor FOREIGN KEY (ReportadaPor) REFERENCES Usuario(Id),
    CONSTRAINT FK_Incidencia_AsignadaA FOREIGN KEY (AsignadaA) REFERENCES Usuario(Id),
    CONSTRAINT CK_Incidencia_Estado CHECK (Estado IN (N'Abierta', N'EnAnalisis', N'Resuelta', N'Cerrada')),
    CONSTRAINT CK_Incidencia_Tipo CHECK (Tipo IN (N'Seguridad', N'Integridad', N'Funcional', N'Disponibilidad')),
    CONSTRAINT CK_Incidencia_Origen CHECK (Origen IN (N'Automatica', N'ReportadaPorUsuario'))
);

CREATE INDEX IX_Incidencia_Pendientes ON Incidencia(Tipo, Fuente, Estado, FechaUltimoEvento);
CREATE INDEX IX_Incidencia_ReportadaPor ON Incidencia(ReportadaPor, FechaDeteccion);

-- Historial de cada incidencia: alta, cambios de estado, responsable y eventos
-- sumados. DVH generico.
CREATE TABLE IncidenciaHistorial (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    IncidenciaId        INT             NOT NULL,
    Fecha               DATETIME        NOT NULL,
    UsuarioId           INT             NULL,          -- NULL: lo hizo el sistema
    EstadoAnterior      NVARCHAR(20)    NULL,
    EstadoNuevo         NVARCHAR(20)    NOT NULL,
    Comentario          NVARCHAR(1000)  NOT NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_IncidenciaHistorial PRIMARY KEY (Id),
    CONSTRAINT FK_IncidenciaHistorial_Incidencia FOREIGN KEY (IncidenciaId) REFERENCES Incidencia(Id),
    CONSTRAINT FK_IncidenciaHistorial_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id)
);

CREATE INDEX IX_IncidenciaHistorial_Incidencia ON IncidenciaHistorial(IncidenciaId, Id);

-- Pedidos de recuperacion de contrasena (RF-07). DVH generico. Del token solo se
-- guarda el SHA-256: quien lea la tabla no puede usar los links pendientes.
CREATE TABLE RecuperacionClave (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    UsuarioId           INT             NOT NULL,
    TokenHash           NVARCHAR(64)    NOT NULL,      -- SHA-256 (hex) del token del link
    FechaCreacion       DATETIME        NOT NULL,
    FechaExpiracion     DATETIME        NOT NULL,
    Usado               BIT             NOT NULL CONSTRAINT DF_RecuperacionClave_Usado DEFAULT 0,
    FechaUso            DATETIME        NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_RecuperacionClave PRIMARY KEY (Id),
    CONSTRAINT UQ_RecuperacionClave_Token UNIQUE (TokenHash),
    CONSTRAINT FK_RecuperacionClave_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),
    CONSTRAINT CK_RecuperacionClave_Rango CHECK (FechaExpiracion > FechaCreacion)
);

CREATE INDEX IX_RecuperacionClave_Usuario ON RecuperacionClave(UsuarioId, FechaCreacion);

-- Sesiones de los usuarios (M-06). DVH generico. Del token de la cookie IM_Auth solo
-- se guarda el SHA-256; la IP y el navegador van cifrados (IpHash para agrupar).
CREATE TABLE SesionActiva (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    UsuarioId           INT             NOT NULL,
    TokenHash           NVARCHAR(64)    NOT NULL,      -- SHA-256 (hex) del token de la sesion
    IpHash              VARBINARY(32)   NULL,          -- dbo.fn_HashIp(Ip)
    Ip                  VARBINARY(MAX)  NULL,          -- cifrado
    Navegador           VARBINARY(MAX)  NULL,          -- cifrado (User-Agent)
    Inicio              DATETIME        NOT NULL,
    UltimoAcceso        DATETIME        NOT NULL,      -- se graba como mucho una vez por minuto
    CerradaEn           DATETIME        NULL,
    CerradaPor          INT             NULL,          -- NULL: la cerro el sistema (vencimiento)
    MotivoCierre        NVARCHAR(20)    NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_SesionActiva PRIMARY KEY (Id),
    CONSTRAINT UQ_SesionActiva_Token UNIQUE (TokenHash),
    CONSTRAINT FK_SesionActiva_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),
    CONSTRAINT FK_SesionActiva_CerradaPor FOREIGN KEY (CerradaPor) REFERENCES Usuario(Id),
    CONSTRAINT CK_SesionActiva_Motivo CHECK (MotivoCierre IN (N'Logout', N'Vencimiento', N'Forzado', N'Bloqueo',
        N'CambioClave', N'Baja', N'Invalidada')),
    CONSTRAINT CK_SesionActiva_Cierre CHECK ((CerradaEn IS NULL AND MotivoCierre IS NULL)
        OR (CerradaEn IS NOT NULL AND MotivoCierre IS NOT NULL)),
    CONSTRAINT CK_SesionActiva_Fechas CHECK (UltimoAcceso >= Inicio)
);

CREATE INDEX IX_SesionActiva_Usuario ON SesionActiva(UsuarioId, CerradaEn);
CREATE INDEX IX_SesionActiva_Abiertas ON SesionActiva(CerradaEn, UltimoAcceso);

-- Doble factor TOTP (M-02). DVH generico. El secreto va cifrado; UltimoPaso es el
-- ultimo periodo de 30 s aceptado (un codigo no sirve dos veces).
CREATE TABLE UsuarioDobleFactor (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    UsuarioId           INT             NOT NULL,
    Secreto             VARBINARY(MAX)  NOT NULL,      -- cifrado (clave Base32)
    Confirmado          BIT             NOT NULL CONSTRAINT DF_UsuarioDobleFactor_Confirmado DEFAULT 0,
    FechaAlta           DATETIME        NOT NULL,
    FechaConfirmacion   DATETIME        NULL,
    UltimoPaso          BIGINT          NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_UsuarioDobleFactor PRIMARY KEY (Id),
    CONSTRAINT UQ_UsuarioDobleFactor_Usuario UNIQUE (UsuarioId),
    CONSTRAINT FK_UsuarioDobleFactor_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id),
    CONSTRAINT CK_UsuarioDobleFactor_Confirmacion CHECK (Confirmado = 0 OR FechaConfirmacion IS NOT NULL)
);

-- Codigos de recuperacion de un solo uso (M-02). DVH generico. Solo el hash (PBKDF2).
CREATE TABLE CodigoRecuperacion (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    UsuarioId           INT             NOT NULL,
    CodigoHash          NVARCHAR(200)   NOT NULL,
    FechaAlta           DATETIME        NOT NULL,
    UsadoEn             DATETIME        NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_CodigoRecuperacion PRIMARY KEY (Id),
    CONSTRAINT FK_CodigoRecuperacion_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id)
);

CREATE INDEX IX_CodigoRecuperacion_Usuario ON CodigoRecuperacion(UsuarioId, UsadoEn);

-- Siniestros (M-01). DVH generico. La cantidad de siniestros de un cliente se calcula
-- de aca (aprobados o pagados de los ultimos SINIESTROS_ANIOS anios). EsHistorico: viene
-- del valor que antes se cargaba a mano, y es el unico caso sin poliza ni vehiculo.
CREATE TABLE Siniestro (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Numero              NVARCHAR(20)    NOT NULL,      -- SIN-yyyyMMdd-nnn
    ClienteId           INT             NOT NULL,
    PolizaId            INT             NULL,
    VehiculoId          INT             NULL,
    FechaOcurrencia     DATE            NOT NULL,
    FechaDenuncia       DATETIME        NOT NULL,
    Tipo                NVARCHAR(20)    NOT NULL,
    Descripcion         VARBINARY(MAX)  NOT NULL,      -- cifrado
    MontoEstimado       DECIMAL(18,2)   NULL,
    MontoAprobado       DECIMAL(18,2)   NULL,
    Estado              NVARCHAR(20)    NOT NULL,
    EsHistorico         BIT             NOT NULL CONSTRAINT DF_Siniestro_EsHistorico DEFAULT 0,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Siniestro PRIMARY KEY (Id),
    CONSTRAINT UQ_Siniestro_Numero UNIQUE (Numero),
    CONSTRAINT FK_Siniestro_Cliente  FOREIGN KEY (ClienteId)  REFERENCES Cliente(Id),
    CONSTRAINT FK_Siniestro_Poliza   FOREIGN KEY (PolizaId)   REFERENCES Poliza(Id),
    CONSTRAINT FK_Siniestro_Vehiculo FOREIGN KEY (VehiculoId) REFERENCES Vehiculo(Id),
    CONSTRAINT CK_Siniestro_Tipo CHECK (Tipo IN (N'Choque', N'Robo', N'Incendio', N'Granizo', N'Cristales', N'Otro')),
    CONSTRAINT CK_Siniestro_Estado CHECK (Estado IN (N'Denunciado', N'EnEvaluacion', N'Aprobado', N'Rechazado', N'Pagado')),
    CONSTRAINT CK_Siniestro_Montos CHECK ((MontoEstimado IS NULL OR MontoEstimado > 0) AND (MontoAprobado IS NULL OR MontoAprobado > 0)),
    CONSTRAINT CK_Siniestro_Historico CHECK (EsHistorico = 1
        OR (PolizaId IS NOT NULL AND VehiculoId IS NOT NULL AND MontoEstimado IS NOT NULL))
);

CREATE INDEX IX_Siniestro_Cliente ON Siniestro(ClienteId, Estado, FechaOcurrencia);
CREATE INDEX IX_Siniestro_Poliza ON Siniestro(PolizaId);

-- Historial de cada siniestro: un registro por cambio de estado. DVH generico.
CREATE TABLE SiniestroHistorial (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    SiniestroId         INT             NOT NULL,
    Fecha               DATETIME        NOT NULL,
    UsuarioId           INT             NULL,          -- NULL: lo hizo el sistema
    EstadoAnterior      NVARCHAR(20)    NULL,
    EstadoNuevo         NVARCHAR(20)    NOT NULL,
    Comentario          VARBINARY(MAX)  NOT NULL,      -- cifrado
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_SiniestroHistorial PRIMARY KEY (Id),
    CONSTRAINT FK_SiniestroHistorial_Siniestro FOREIGN KEY (SiniestroId) REFERENCES Siniestro(Id),
    CONSTRAINT FK_SiniestroHistorial_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id)
);

CREATE INDEX IX_SiniestroHistorial_Siniestro ON SiniestroHistorial(SiniestroId, Id);

-- Cuotas de las polizas (M-04). DVH generico. Las genera la emision (y la renovacion, por el
-- periodo que se agrega); la suma da exacta la prima. Una poliza sin cuotas es anterior a
-- M-04 y no entra en el control de mora.
CREATE TABLE Cuota (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    PolizaId            INT             NOT NULL,
    Numero              INT             NOT NULL,
    FechaVencimiento    DATE            NOT NULL,
    Importe             DECIMAL(18,2)   NOT NULL,
    Estado              NVARCHAR(20)    NOT NULL,
    FechaPago           DATETIME        NULL,
    MedioPago           NVARCHAR(20)    NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Cuota PRIMARY KEY (Id),
    CONSTRAINT UQ_Cuota_PolizaNumero UNIQUE (PolizaId, Numero),
    CONSTRAINT FK_Cuota_Poliza FOREIGN KEY (PolizaId) REFERENCES Poliza(Id),
    CONSTRAINT CK_Cuota_Numero CHECK (Numero > 0),
    CONSTRAINT CK_Cuota_Importe CHECK (Importe >= 0),
    CONSTRAINT CK_Cuota_Estado CHECK (Estado IN (N'Pendiente', N'Pagada', N'Vencida')),
    CONSTRAINT CK_Cuota_MedioPago CHECK (MedioPago IN (N'Efectivo', N'Transferencia', N'TarjetaDebito', N'TarjetaCredito')),
    CONSTRAINT CK_Cuota_Pago CHECK ((Estado = N'Pagada' AND FechaPago IS NOT NULL AND MedioPago IS NOT NULL)
        OR (Estado <> N'Pagada' AND FechaPago IS NULL AND MedioPago IS NULL))
);

CREATE INDEX IX_Cuota_EstadoVencimiento ON Cuota(Estado, FechaVencimiento) INCLUDE (PolizaId);

-- Historial de cambios campo por campo (M-05). DVH generico. Una fila por cada campo que cambio
-- en una modificacion, escrita en la misma transaccion. Los valores van cifrados y la
-- contrasena no se registra nunca. En Configuracion, Campo es la clave del parametro.
CREATE TABLE AuditoriaCambio (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Tabla               NVARCHAR(50)    NOT NULL,
    RegistroId          INT             NOT NULL,
    Campo               NVARCHAR(50)    NOT NULL,
    ValorAnterior       VARBINARY(MAX)  NULL,
    ValorNuevo          VARBINARY(MAX)  NULL,
    UsuarioId           INT             NULL,
    Fecha               DATETIME        NOT NULL,
    IpHash              VARBINARY(32)   NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_AuditoriaCambio PRIMARY KEY (Id),
    CONSTRAINT FK_AuditoriaCambio_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id)
);

CREATE INDEX IX_AuditoriaCambio_Registro ON AuditoriaCambio(Tabla, RegistroId, Id);
CREATE INDEX IX_AuditoriaCambio_Fecha ON AuditoriaCambio(Fecha);

-- =============================================================================
-- 7. INTEGRIDAD - DigitoVerificador (DVV agregado por tabla protegida)
-- =============================================================================

CREATE TABLE DigitoVerificador (
    Tabla         NVARCHAR(50)    NOT NULL,
    DVV           NVARCHAR(80)    NOT NULL,  -- tablas genericas: "v2:" + SHA-256 encadenado
    FechaCalculo  DATETIME        NOT NULL CONSTRAINT DF_DV_FechaCalculo DEFAULT GETDATE(),
    CONSTRAINT PK_DigitoVerificador PRIMARY KEY (Tabla)
);

-- =============================================================================
-- 7a. CONFIGURACION - parametros del sistema editables desde la app, con DVH
--     generico (011): umbrales de seguridad, tiempo de sesion, intentos antes del
--     bloqueo, intervalo del backup al iniciar sesion. La clave primaria es Clave;
--     Id (identity) ordena el DVV encadenado. La app la crea sellada si falta.
-- =============================================================================

CREATE TABLE Configuracion (
    Clave             NVARCHAR(50)  NOT NULL CONSTRAINT PK_Configuracion PRIMARY KEY,
    Valor             NVARCHAR(200) NOT NULL,
    FechaModificacion DATETIME2     NULL,
    ModificadoPor     INT           NULL,
    Id                INT           IDENTITY(1,1) NOT NULL CONSTRAINT UQ_Configuracion_Id UNIQUE,
    DVH               NVARCHAR(64)  NULL
);

-- =============================================================================
-- 7b. MULTIIDIOMA - Idioma y Traduccion (catalogos, sin DVH)
-- =============================================================================

CREATE TABLE Idioma (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    Codigo              NVARCHAR(5)     NOT NULL,
    Nombre              NVARCHAR(50)    NOT NULL,
    EsDefecto           BIT             NOT NULL CONSTRAINT DF_Idioma_EsDefecto DEFAULT 0,
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Idioma_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    Activo              BIT             NOT NULL CONSTRAINT DF_Idioma_Activo DEFAULT 1,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Idioma PRIMARY KEY (Id),
    CONSTRAINT UQ_Idioma_Codigo UNIQUE (Codigo),
    CONSTRAINT FK_Idioma_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Idioma_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
);

-- Clave unica por idioma; Modulo agrupa en el ABM. Se borra fisicamente.
CREATE TABLE Traduccion (
    Id                  INT             IDENTITY(1,1) NOT NULL,
    IdiomaId            INT             NOT NULL,
    Clave               NVARCHAR(100)   NOT NULL,
    Texto               NVARCHAR(500)   NOT NULL,
    Modulo              NVARCHAR(50)    NULL,
    FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Traduccion_FechaCreacion DEFAULT GETDATE(),
    FechaModificacion   DATETIME        NULL,
    CreadoPor           INT             NULL,
    ModificadoPor       INT             NULL,
    DVH                 NVARCHAR(64)    NULL,
    CONSTRAINT PK_Traduccion PRIMARY KEY (Id),
    CONSTRAINT UQ_Traduccion_IdiomaClave UNIQUE (IdiomaId, Clave),
    CONSTRAINT FK_Traduccion_Idioma        FOREIGN KEY (IdiomaId)      REFERENCES Idioma(Id),
    CONSTRAINT FK_Traduccion_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
    CONSTRAINT FK_Traduccion_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
);

CREATE INDEX IX_Traduccion_Idioma ON Traduccion(IdiomaId);

-- =============================================================================
-- 8. VISTAS
-- =============================================================================
GO

-- La vista descifra en el motor: un SELECT sobre ella devuelve los datos legibles.
CREATE VIEW VW_ClienteCompleto AS
SELECT
    c.Id,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Dni))      AS Dni,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Nombre))   AS Nombre,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Apellido)) AS Apellido,
    c.FechaNacimiento,
    DATEDIFF(YEAR, c.FechaNacimiento, GETDATE())
        - CASE WHEN MONTH(c.FechaNacimiento) > MONTH(GETDATE())
                 OR (MONTH(c.FechaNacimiento) = MONTH(GETDATE()) AND DAY(c.FechaNacimiento) > DAY(GETDATE()))
               THEN 1 ELSE 0 END                                          AS Edad,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Email))        AS Email,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Telefono))     AS Telefono,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Direccion))    AS Direccion,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.CodigoPostal)) AS CodigoPostal,
    c.AntecedentesNegativos,
    -- Calculada (M-01), igual que BO_Siniestro: aprobados o pagados de los ultimos
    -- SINIESTROS_ANIOS anios (de 1 a 20; 5 si falta o no es valido).
    (SELECT COUNT(1) FROM Siniestro s
      WHERE s.ClienteId = c.Id AND s.Estado IN (N'Aprobado', N'Pagado')
        AND s.FechaOcurrencia >= DATEADD(YEAR, -ISNULL((SELECT TRY_CONVERT(INT, g.Valor) FROM Configuracion g
                WHERE g.Clave = N'SINIESTROS_ANIOS' AND TRY_CONVERT(INT, g.Valor) BETWEEN 1 AND 20), 5),
              CAST(GETDATE() AS DATE)))                                                    AS CantidadSiniestros,
    c.Validado,
    (SELECT COUNT(1) FROM Vehiculo v WHERE v.ClienteId = c.Id AND v.Activo = 1)            AS CantidadVehiculos,
    (SELECT COUNT(1) FROM Poliza p   WHERE p.ClienteId = c.Id AND p.Activo = 1 AND p.Estado = 1) AS PolizasVigentes,
    c.Activo
FROM Cliente c
WHERE c.Activo = 1;
GO

CREATE VIEW VW_PolizaActiva AS
SELECT p.*
FROM Poliza p
WHERE p.Activo = 1 AND p.Estado IN (1, 6);
GO

-- =============================================================================
-- CHECK DE TipoEndoso (008_check_tipo_endoso.sql)
-- =============================================================================
IF OBJECT_ID('CK_EndosoPoliza_TipoEndoso', 'C') IS NULL
    ALTER TABLE EndosoPoliza WITH CHECK ADD CONSTRAINT CK_EndosoPoliza_TipoEndoso
        CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'));

IF OBJECT_ID('CK_PolizaVersion_TipoEndoso', 'C') IS NULL
    ALTER TABLE PolizaVersion WITH CHECK ADD CONSTRAINT CK_PolizaVersion_TipoEndoso
        CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'));
GO

-- =============================================================================
-- FUNCIONES AUXILIARES (se borran al final)
-- =============================================================================
-- SHA-256 en hexadecimal sobre UTF-8, como Sha256Hex en C#.
CREATE FUNCTION dbo.tmp_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO
CREATE FUNCTION dbo.tmp_Base64 (@b VARBINARY(MAX)) RETURNS NVARCHAR(MAX) AS
BEGIN
    RETURN CAST(N'' AS XML).value('xs:base64Binary(sql:variable("@b"))', 'NVARCHAR(MAX)');
END
GO
-- Decimal sin ceros de escala ("0.####" invariante).
CREATE FUNCTION dbo.tmp_Dec (@d DECIMAL(28,8)) RETURNS NVARCHAR(50) AS
BEGIN
    RETURN FORMAT(@d, '0.############################', 'en-US');
END
GO
CREATE FUNCTION dbo.tmp_Bit (@b BIT) RETURNS NVARCHAR(5) AS
BEGIN
    RETURN CASE @b WHEN 1 THEN N'True' WHEN 0 THEN N'False' END;
END
GO
CREATE FUNCTION dbo.tmp_Desc (@c VARBINARY(MAX)) RETURNS NVARCHAR(MAX) AS
BEGIN
    RETURN CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, @c));
END
GO

-- =============================================================================
-- DATOS DE DEMO Y DIGITOS VERIFICADORES (todo o nada)
-- =============================================================================
BEGIN TRY
    BEGIN TRANSACTION;

    OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
    DECLARE @Clave UNIQUEIDENTIFIER = KEY_GUID('ClaveInsurMaster');
    DECLARE @Ahora DATETIME = GETDATE();
    DECLARE @Hoy DATE = @Ahora;
    DECLARE @Sello NVARCHAR(14) = FORMAT(@Ahora, 'yyyyMMddHHmmss', 'en-US');

    -- Usuario (5)
    SET IDENTITY_INSERT Usuario ON;
    INSERT INTO Usuario (Id, NombreUsuario, Email, PasswordHash, Bloqueado, IntentosFallidos, FechaCreacion, Activo) VALUES
        (1, N'webmaster', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'webmaster@cotizador.com')), N'pbkdf2:100000:9d0a2d6a35e7a3a129b00a88c0b06d34:9003c7cc78ad84522f667ce3d7b94a984c98518f84180f1abd8a1a91b3aeb0a4', 0, 0, DATEADD(MILLISECOND, -63123, @Ahora), 1),
        (2, N'admin', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'admin@cotizador.com')), N'pbkdf2:100000:5c56b428bcf2b7e2ec8b83c451027cd2:712730bc2e87a91bdbd271d27ff1eb31c031bbfcadf07dfc940d429b1d0b57a8', 0, 0, DATEADD(MILLISECOND, -62853, @Ahora), 1),
        (3, N'supervisor', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'supervisor@cotizador.com')), N'pbkdf2:100000:042ce67405d043727ff60d8f98c2986f:3c61111cc6d22e4cf3cd74d70b29c4d490777fc96a1c1e2bb02f4d6a564de001', 0, 0, DATEADD(MILLISECOND, -62586, @Ahora), 1),
        (4, N'operador', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'operador@cotizador.com')), N'pbkdf2:100000:6b268d8273e09fd593f3a07600c8a6b3:92394f6f0f741770a6b8ac60ab17c020890f3270260f70284c854e3dea2a5c99', 0, 0, DATEADD(MILLISECOND, -62320, @Ahora), 1),
        (5, N'operador2', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'operador2@cotizador.com')), N'pbkdf2:100000:ffcb1c7437be8bac9dba8483b55f23e4:07ce2bc12692c709b4805b5d81643c5431f78da851d922d7f448123007a05765', 0, 0, DATEADD(MILLISECOND, -62050, @Ahora), 1);
    SET IDENTITY_INSERT Usuario OFF;
    -- Usuarios de demo con contrasenas conocidas: cambio obligatorio en el primer ingreso
    -- (A-01). En Debug cada uno lo puede saltear una vez; en Release no.
    UPDATE Usuario SET DebeCambiarClave = 1;

    -- Componente (26). Las patentes agregadas despues de la semilla original van al
    -- final, como en una base migrada (DatosSemilla.PatentesNuevas / script 009).
    SET IDENTITY_INSERT Componente ON;
    INSERT INTO Componente (Id, Nombre, TipoComponente, Codigo, EsSistema, FechaCreacion, Activo) VALUES
        (1, N'Administracion de Clientes', N'Patente', N'ABM_CLIENTE', 1, DATEADD(MILLISECOND, -63423, @Ahora), 1),
        (2, N'Administracion de Vehiculos', N'Patente', N'ABM_VEHICULO', 1, DATEADD(MILLISECOND, -63420, @Ahora), 1),
        (3, N'Realizar Cotizaciones', N'Patente', N'COTIZAR', 1, DATEADD(MILLISECOND, -63416, @Ahora), 1),
        (4, N'Emitir Polizas', N'Patente', N'EMITIR_POLIZA', 1, DATEADD(MILLISECOND, -63416, @Ahora), 1),
        (5, N'Realizar Endosos', N'Patente', N'ENDOSAR_POLIZA', 1, DATEADD(MILLISECOND, -63416, @Ahora), 1),
        (6, N'Administracion de Tipos de Cobertura', N'Patente', N'ABM_COBERTURA', 1, DATEADD(MILLISECOND, -63416, @Ahora), 1),
        (7, N'Administracion de Factores de Riesgo', N'Patente', N'ABM_FACTOR', 1, DATEADD(MILLISECOND, -63406, @Ahora), 1),
        (8, N'Administracion de Productos', N'Patente', N'ABM_PRODUCTO', 1, DATEADD(MILLISECOND, -63406, @Ahora), 1),
        (9, N'Administracion de Descuentos', N'Patente', N'ABM_DESCUENTO', 1, DATEADD(MILLISECOND, -63406, @Ahora), 1),
        (10, N'Administracion de Usuarios', N'Patente', N'ABM_USUARIO', 1, DATEADD(MILLISECOND, -63403, @Ahora), 1),
        (11, N'Administracion de Familias', N'Patente', N'ABM_FAMILIA', 1, DATEADD(MILLISECOND, -63403, @Ahora), 1),
        (12, N'Administracion de Patentes', N'Patente', N'ABM_PATENTE', 1, DATEADD(MILLISECOND, -63403, @Ahora), 1),
        (13, N'Administracion de Idiomas', N'Patente', N'ABM_IDIOMA', 1, DATEADD(MILLISECOND, -63400, @Ahora), 1),
        (14, N'Ver Bitacora del sistema', N'Patente', N'VER_BITACORA', 1, DATEADD(MILLISECOND, -63400, @Ahora), 1),
        (15, N'Acceso de emergencia con bypass de DV', N'Patente', N'WEBMASTER', 1, DATEADD(MILLISECOND, -63396, @Ahora), 1),
        (16, N'Operador', N'Familia', NULL, 1, DATEADD(MILLISECOND, -63396, @Ahora), 1),
        (17, N'Supervisor', N'Familia', NULL, 1, DATEADD(MILLISECOND, -63390, @Ahora), 1),
        (18, N'Administrador', N'Familia', NULL, 1, DATEADD(MILLISECOND, -63386, @Ahora), 1),
        (19, N'Webmaster', N'Familia', NULL, 1, DATEADD(MILLISECOND, -63386, @Ahora), 1),
        (20, N'Bloqueo y desbloqueo de usuarios', N'Patente', N'BLOQUEAR_USUARIO', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (21, N'Administracion del asistente de ayuda', N'Patente', N'ABM_CHATBOT', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (22, N'Gestion de incidencias', N'Patente', N'GESTIONAR_INCIDENCIAS', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (23, N'Ver reportes de gestion', N'Patente', N'VER_REPORTES', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (24, N'Denuncia de siniestros', N'Patente', N'DENUNCIAR_SINIESTRO', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (25, N'Resolucion de siniestros', N'Patente', N'RESOLVER_SINIESTRO', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1),
        (26, N'Registro de pagos de cuotas', N'Patente', N'REGISTRAR_PAGO', 1, DATEADD(MILLISECOND, -60500, @Ahora), 1);
    SET IDENTITY_INSERT Componente OFF;

    -- FamiliaHijo (38)
    INSERT INTO FamiliaHijo (FamiliaId, HijoId) VALUES
        (16, 1),
        (16, 2),
        (16, 3),
        (16, 4),
        (17, 1),
        (17, 2),
        (17, 3),
        (17, 4),
        (17, 5),
        (18, 1),
        (18, 2),
        (18, 3),
        (18, 4),
        (18, 5),
        (18, 6),
        (18, 7),
        (18, 8),
        (18, 9),
        (18, 10),
        (18, 11),
        (18, 12),
        (18, 13),
        (18, 14),
        (19, 14),
        (19, 15),
        (19, 20),
        (18, 21),
        (19, 22),
        (17, 23),
        (18, 23),
        (16, 24),
        (17, 24),
        (18, 24),
        (17, 25),
        (18, 25),
        (16, 26),
        (17, 26),
        (18, 26);

    -- UsuarioComponente (5)
    INSERT INTO UsuarioComponente (UsuarioId, ComponenteId) VALUES
        (1, 19),
        (2, 18),
        (3, 17),
        (4, 16),
        (5, 16);

    -- Producto (3)
    SET IDENTITY_INSERT Producto ON;
    INSERT INTO Producto (Id, Nombre, TipoSeguro, PrimaBase, EdadMinima, EdadMaxima, AnioMinimoVehiculo, Descripcion, FechaCreacion, Activo) VALUES
        (1, N'Auto Particular Standard', N'AUTO_PARTICULAR', 50000.00, 18, 75, 1990, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cobertura para vehiculos de uso particular.')), DATEADD(MILLISECOND, -62020, @Ahora), 1),
        (2, N'Auto Comercial Flota', N'AUTO_COMERCIAL', 80000.00, 21, 70, 2000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Para vehiculos de uso comercial o flotas corporativas.')), DATEADD(MILLISECOND, -62006, @Ahora), 1),
        (3, N'Moto Standard', N'MOTO', 30000.00, 18, 65, 2000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cobertura para motocicletas particulares.')), DATEADD(MILLISECOND, -62000, @Ahora), 1);
    SET IDENTITY_INSERT Producto OFF;

    -- TipoCobertura (5)
    SET IDENTITY_INSERT TipoCobertura ON;
    INSERT INTO TipoCobertura (Id, Nombre, Tipo, PorcentajePrima, Franquicia, LimiteCobertura, SumaAsegurada, PrimaBase, Descripcion, FechaCreacion, Activo) VALUES
        (1, N'RC Basica', 1, 0.00, 0.00, NULL, 5000000.00, 30000.00, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Responsabilidad civil obligatoria a terceros.')), DATEADD(MILLISECOND, -61986, @Ahora), 1),
        (2, N'Terceros Completos Plata', 2, 15.00, 50000.00, 10000000.00, 10000000.00, 40000.00, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Terceros + robo e incendio total.')), DATEADD(MILLISECOND, -61973, @Ahora), 1),
        (3, N'Terceros Completos Oro', 2, 25.00, 30000.00, 15000000.00, 15000000.00, 55000.00, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Terceros + robo total, parcial e incendio.')), DATEADD(MILLISECOND, -61966, @Ahora), 1),
        (4, N'Todo Riesgo Plata', 3, 50.00, 80000.00, 20000000.00, 20000000.00, 80000.00, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Todo riesgo con franquicia.')), DATEADD(MILLISECOND, -61960, @Ahora), 1),
        (5, N'Todo Riesgo Premium', 3, 80.00, 40000.00, 30000000.00, 30000000.00, 120000.00, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Todo riesgo full sin restricciones.')), DATEADD(MILLISECOND, -61953, @Ahora), 1);
    SET IDENTITY_INSERT TipoCobertura OFF;

    -- FactorRiesgo (30)
    SET IDENTITY_INSERT FactorRiesgo ON;
    INSERT INTO FactorRiesgo (Id, Tipo, Clave, Multiplicador, Descripcion, FechaCreacion, Activo) VALUES
        (1, 1, N'18-25', 1.4000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Conductor joven')), DATEADD(MILLISECOND, -61940, @Ahora), 1),
        (2, 1, N'26-35', 1.1000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Adulto joven')), DATEADD(MILLISECOND, -61926, @Ahora), 1),
        (3, 1, N'36-50', 1.0000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Adulto')), DATEADD(MILLISECOND, -61920, @Ahora), 1),
        (4, 1, N'51-65', 1.0500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Adulto mayor')), DATEADD(MILLISECOND, -61913, @Ahora), 1),
        (5, 1, N'66+', 1.2500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Tercera edad')), DATEADD(MILLISECOND, -61906, @Ahora), 1),
        (6, 2, N'CABA', 1.3000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Capital Federal')), DATEADD(MILLISECOND, -61900, @Ahora), 1),
        (7, 2, N'GBA', 1.1500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Gran Buenos Aires')), DATEADD(MILLISECOND, -61893, @Ahora), 1),
        (8, 2, N'INTERIOR', 1.0000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Interior del pais')), DATEADD(MILLISECOND, -61886, @Ahora), 1),
        (9, 2, N'RURAL', 0.9000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Zona rural')), DATEADD(MILLISECOND, -61880, @Ahora), 1),
        (10, 3, N'0-3', 1.2000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Vehiculo nuevo (mayor valor)')), DATEADD(MILLISECOND, -61873, @Ahora), 1),
        (11, 3, N'4-7', 1.0500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Vehiculo seminuevo')), DATEADD(MILLISECOND, -61870, @Ahora), 1),
        (12, 3, N'8-15', 1.0000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Vehiculo de uso')), DATEADD(MILLISECOND, -61860, @Ahora), 1),
        (13, 3, N'16+', 1.1500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Vehiculo antiguo')), DATEADD(MILLISECOND, -61856, @Ahora), 1),
        (14, 4, N'SEDAN', 1.0000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Sedan estandar')), DATEADD(MILLISECOND, -61850, @Ahora), 1),
        (15, 4, N'FAMILIAR', 0.9500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Familiar / hatchback')), DATEADD(MILLISECOND, -61843, @Ahora), 1),
        (16, 4, N'SUV', 1.2000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'SUV')), DATEADD(MILLISECOND, -61843, @Ahora), 1),
        (17, 4, N'CAMIONETA', 1.1000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Pick-up / camioneta')), DATEADD(MILLISECOND, -61830, @Ahora), 1),
        (18, 4, N'COMERCIAL', 1.3000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Uso comercial')), DATEADD(MILLISECOND, -61826, @Ahora), 1),
        (19, 4, N'DEPORTIVO', 1.5000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Deportivo')), DATEADD(MILLISECOND, -61820, @Ahora), 1),
        (20, 4, N'COUPE', 1.3000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Coupe')), DATEADD(MILLISECOND, -61813, @Ahora), 1),
        (21, 4, N'PREMIUM', 1.4000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Premium')), DATEADD(MILLISECOND, -61813, @Ahora), 1),
        (22, 4, N'LUJO', 1.6000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Lujo')), DATEADD(MILLISECOND, -61800, @Ahora), 1),
        (23, 4, N'MOTO', 1.2500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Motocicleta')), DATEADD(MILLISECOND, -61796, @Ahora), 1),
        (24, 5, N'0', 1.0000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Sin siniestros')), DATEADD(MILLISECOND, -61790, @Ahora), 1),
        (25, 5, N'1', 1.1000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'1 siniestro')), DATEADD(MILLISECOND, -61783, @Ahora), 1),
        (26, 5, N'2', 1.2500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'2 siniestros')), DATEADD(MILLISECOND, -61780, @Ahora), 1),
        (27, 5, N'3', 1.5000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'3 siniestros')), DATEADD(MILLISECOND, -61773, @Ahora), 1),
        (28, 5, N'4+', 1.8000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'4 o mas siniestros')), DATEADD(MILLISECOND, -61763, @Ahora), 1),
        (29, 6, N'LIMPIO', 0.9500, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Historial sin observaciones')), DATEADD(MILLISECOND, -61756, @Ahora), 1),
        (30, 6, N'CON_OBS', 1.1000, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Historial con observaciones')), DATEADD(MILLISECOND, -61750, @Ahora), 1);
    SET IDENTITY_INSERT FactorRiesgo OFF;

    -- Descuento (5)
    SET IDENTITY_INSERT Descuento ON;
    INSERT INTO Descuento (Id, Codigo, Nombre, Tipo, Valor, ValorExtra, MontoMinimo, FechaInicioVigencia, FechaFinVigencia, RequiereAprobacion, Descripcion, FechaCreacion, Activo) VALUES
        (1, N'PROMO_BIENVENIDA', N'Promo Bienvenida', N'PORCENTAJE', 10.00, NULL, NULL, NULL, NULL, 0, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'10% off en la primera contratacion.')), DATEADD(MILLISECOND, -61740, @Ahora), 1),
        (2, N'MULTIPLE_VEH', N'Descuento Flota', N'PORCENTAJE', 15.00, NULL, NULL, NULL, NULL, 0, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'15% off al asegurar 2 o mas vehiculos.')), DATEADD(MILLISECOND, -61726, @Ahora), 1),
        (3, N'FIDELIDAD', N'Cliente Fidelizado', N'PORCENTAJE', 5.00, NULL, NULL, NULL, NULL, 0, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'5% off para renovaciones de clientes activos.')), DATEADD(MILLISECOND, -61716, @Ahora), 1),
        (4, N'PROMO_OTONO', N'Promo Otono (monto fijo)', N'MONTO_FIJO', 5000.00, NULL, NULL, DATEADD(MONTH, -1, @Hoy), DATEADD(MONTH, 2, @Hoy), 0, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'$5.000 off por temporada de otono.')), DATEADD(MILLISECOND, -61713, @Ahora), 1),
        (5, N'ESCALONADO_PREMIUM', N'Escalonado Premium', N'ESCALONADO', 8.00, 4.00, 100000.00, NULL, NULL, 1, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'8% base, 4% adicional sobre primas mayores a $100.000. Requiere aprobacion.')), DATEADD(MILLISECOND, -61703, @Ahora), 1);
    SET IDENTITY_INSERT Descuento OFF;

    -- Cliente (3)
    SET IDENTITY_INSERT Cliente ON;
    INSERT INTO Cliente (Id, Dni, DniHash, Nombre, Apellido, FechaNacimiento, Email, Telefono, Direccion, CodigoPostal, AntecedentesNegativos, Validado, RequiereAprobacionEspecial, FechaCreacion, Activo) VALUES
        (1, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'31163703')), dbo.fn_HashDni(N'31163703'), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Juan')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Perez')), '19910315', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'juan.perez@example.com')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'11-4444-5555')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Av Corrientes 1234')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'CABA')), 0, 1, 0, DATEADD(MILLISECOND, -61656, @Ahora), 1),
        (2, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'37843948')), dbo.fn_HashDni(N'37843948'), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Maria')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Gonzalez')), '19980720', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'maria.g@example.com')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'11-5555-6666')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Av Mitre 567, Avellaneda')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'GBA')), 0, 1, 0, DATEADD(MILLISECOND, -61616, @Ahora), 1),
        (3, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'20622679')), dbo.fn_HashDni(N'20622679'), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Carlos')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Rodriguez')), '19711105', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'carlos.r@example.com')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'351-444-5555')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9 de Julio 890, Cordoba')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'INTERIOR')), 0, 1, 0, DATEADD(MILLISECOND, -61583, @Ahora), 1);
    SET IDENTITY_INSERT Cliente OFF;

    -- Vehiculo (5)
    SET IDENTITY_INSERT Vehiculo ON;
    INSERT INTO Vehiculo (Id, ClienteId, Patente, Marca, Modelo, AnioFabricacion, NumeroMotor, NumeroChasis, TipoVehiculo, ValorMercado, ValorAsegurado, Validado, FechaCreacion, Activo) VALUES
        (1, 1, N'AB123CD', N'Toyota', N'Corolla', 2018, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'MTR-AB123')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9BRBLWHE0J0012345')), N'SEDAN', 5000000.00, 5000000.00, 1, DATEADD(MILLISECOND, -61553, @Ahora), 1),
        (2, 1, N'EF456GH', N'Ford', N'EcoSport', 2022, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'MTR-EF456')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9BFZB55H0M8012345')), N'SUV', 10000000.00, 10000000.00, 1, DATEADD(MILLISECOND, -61523, @Ahora), 1),
        (3, 2, N'IJ789KL', N'Volkswagen', N'Gol', 2015, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'MTR-IJ789')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9BWAB45U0FT012345')), N'SEDAN', 3000000.00, 3000000.00, 1, DATEADD(MILLISECOND, -61500, @Ahora), 1),
        (4, 3, N'MN012OP', N'Chevrolet', N'S10', 2020, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'MTR-MN012')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9BG148FK0LC012345')), N'CAMIONETA', 8000000.00, 8000000.00, 1, DATEADD(MILLISECOND, -61486, @Ahora), 1),
        (5, 3, N'QR345ST', N'Honda', N'CG150', 2019, ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'MTR-QR345')), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'9C2JC4110KR012345')), N'MOTO', 1000000.00, 1000000.00, 1, DATEADD(MILLISECOND, -61460, @Ahora), 1);
    SET IDENTITY_INSERT Vehiculo OFF;

    -- Cotizacion (4)
    SET IDENTITY_INSERT Cotizacion ON;
    INSERT INTO Cotizacion (Id, NumeroCotizacion, Fecha, ClienteId, ProductoId, TipoCoberturaId, VigenciaMeses, VigenteHasta, PrimaBase, FactorClienteTotal, MontoDescuentos, PrimaFinal, Estado, FechaCreacion, FechaModificacion, Activo) VALUES
        (1, N'COT-' + @Sello + N'-249', DATEADD(MILLISECOND, -61360, @Ahora), 1, 1, 1, 12, DATEADD(DAY, 15, @Hoy), 100000.00, 1.0450, 0.00, 135850.00, 1, DATEADD(MILLISECOND, -61360, @Ahora), NULL, 1),
        (2, N'COT-' + @Sello + N'-266', DATEADD(MILLISECOND, -61290, @Ahora), 3, 3, 1, 6, DATEADD(DAY, 15, @Hoy), 15000.00, 0.9975, 0.00, 19638.28, 1, DATEADD(MILLISECOND, -61290, @Ahora), NULL, 1),
        (3, N'COT-' + @Sello + N'-399', DATEADD(MILLISECOND, -61220, @Ahora), 1, 1, 2, 12, DATEADD(DAY, 15, @Hoy), 200000.00, 1.0450, 0.00, 353074.15, 2, DATEADD(MILLISECOND, -61220, @Ahora), DATEADD(MILLISECOND, -61120, @Ahora), 1),
        (4, N'COT-' + @Sello + N'-162', DATEADD(MILLISECOND, -61173, @Ahora), 2, 1, 4, 12, DATEADD(DAY, 15, @Hoy), 75000.00, 1.1495, 0.00, 148716.56, 2, DATEADD(MILLISECOND, -61173, @Ahora), DATEADD(MILLISECOND, -60933, @Ahora), 1);
    SET IDENTITY_INSERT Cotizacion OFF;

    -- CotizacionVehiculo (5)
    SET IDENTITY_INSERT CotizacionVehiculo ON;
    INSERT INTO CotizacionVehiculo (Id, CotizacionId, VehiculoId, PrimaVehiculo, FactorAntiguedad, FactorTipoVehiculo, FactorZona, FactorVehiculoTotal) VALUES
        (1, 1, 1, 135850.00, 1.0000, 1.0000, 1.3000, 1.3000),
        (2, 2, 5, 19638.28, 1.0500, 1.2500, 1.0000, 1.3125),
        (3, 3, 1, 156227.50, 1.0000, 1.0000, 1.3000, 1.3000),
        (4, 3, 2, 196846.65, 1.0500, 1.2000, 1.3000, 1.6380),
        (5, 4, 3, 148716.56, 1.0000, 1.0000, 1.1500, 1.1500);
    SET IDENTITY_INSERT CotizacionVehiculo OFF;

    -- FactorRiesgoCliente (4)
    SET IDENTITY_INSERT FactorRiesgoCliente ON;
    INSERT INTO FactorRiesgoCliente (Id, CotizacionId, FactorEdad, FactorAntecedentes, FactorHistorial, FactorTotal) VALUES
        (1, 1, 1.1000, 1.0000, 0.9500, 1.0450),
        (2, 2, 1.0500, 1.0000, 0.9500, 0.9975),
        (3, 3, 1.1000, 1.0000, 0.9500, 1.0450),
        (4, 4, 1.1000, 1.1000, 0.9500, 1.1495);
    SET IDENTITY_INSERT FactorRiesgoCliente OFF;

    -- Poliza (2)
    SET IDENTITY_INSERT Poliza ON;
    INSERT INTO Poliza (Id, NumeroPoliza, CotizacionId, ClienteId, ProductoId, TipoCoberturaId, FechaInicio, FechaFin, Prima, Estado, FormaPago, EstadoPago, FechaCreacion, Activo) VALUES
        (1, N'POL-' + @Sello + N'-472', 3, 1, 1, 2, @Hoy, DATEADD(MONTH, 12, @Hoy), 353074.15, 1, N'CONTADO', N'PENDIENTE', DATEADD(MILLISECOND, -61120, @Ahora), 1),
        (2, N'POL-' + @Sello + N'-859', 4, 2, 1, 4, @Hoy, DATEADD(MONTH, 12, @Hoy), 148716.56, 1, N'MENSUAL', N'PENDIENTE', DATEADD(MILLISECOND, -60933, @Ahora), 1);
    SET IDENTITY_INSERT Poliza OFF;

    -- PolizaVehiculo (3)
    SET IDENTITY_INSERT PolizaVehiculo ON;
    INSERT INTO PolizaVehiculo (Id, PolizaId, VehiculoId, PrimaVehiculo) VALUES
        (1, 1, 1, 156227.50),
        (2, 1, 2, 196846.65),
        (3, 2, 3, 148716.56);
    SET IDENTITY_INSERT PolizaVehiculo OFF;

    -- EndosoPoliza (2)
    SET IDENTITY_INSERT EndosoPoliza ON;
    INSERT INTO EndosoPoliza (Id, PolizaId, TipoEndoso, FechaEndoso, Motivo, DatosNuevos, Revertido) VALUES
        (1, 1, N'Activar', DATEADD(MILLISECOND, -61070, @Ahora), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision')), N'NumeroPoliza=POL-' + @Sello + N'-472;Prima=353074.15', 0),
        (2, 2, N'Activar', DATEADD(MILLISECOND, -60903, @Ahora), ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision')), N'NumeroPoliza=POL-' + @Sello + N'-859;Prima=148716.56', 0);
    SET IDENTITY_INSERT EndosoPoliza OFF;

    -- PolizaVersion (2)
    SET IDENTITY_INSERT PolizaVersion ON;
    INSERT INTO PolizaVersion (Id, PolizaId, NumeroRevision, NumeroEndoso, EndosoId, TipoEndoso, FechaVigencia, TipoCoberturaId, Prima, PrimaAjuste, Estado, FechaInicio, FechaFin, SnapshotVehiculos, Motivo, FechaCreacion) VALUES
        (1, 1, 0, N'EMISION', 1, N'Activar', @Hoy, 2, 353074.15, 0.00, 1, @Hoy, DATEADD(MONTH, 12, @Hoy), N'AB123CD:156227.50;EF456GH:196846.65', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision')), DATEADD(MILLISECOND, -60973, @Ahora)),
        (2, 2, 0, N'EMISION', 2, N'Activar', @Hoy, 4, 148716.56, 0.00, 1, @Hoy, DATEADD(MONTH, 12, @Hoy), N'IJ789KL:148716.56', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision')), DATEADD(MILLISECOND, -60880, @Ahora));
    SET IDENTITY_INSERT PolizaVersion OFF;

    -- Siniestro (2), los dos de Maria Gonzalez: el historico cuenta en su factor de
    -- antecedentes; el rechazado no (sirve para la demo de alteracion por SQL).
    SET IDENTITY_INSERT Siniestro ON;
    INSERT INTO Siniestro (Id, Numero, ClienteId, PolizaId, VehiculoId, FechaOcurrencia, FechaDenuncia, Tipo, Descripcion, MontoEstimado, MontoAprobado, Estado, EsHistorico) VALUES
        (1, N'SIN-' + LEFT(@Sello, 8) + N'-001', 2, NULL, NULL, @Hoy, DATEADD(MILLISECOND, -61590, @Ahora), N'Otro', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Migrado del valor manual')), NULL, NULL, N'Aprobado', 1),
        (2, N'SIN-' + LEFT(@Sello, 8) + N'-002', 2, 2, 3, @Hoy, DATEADD(MILLISECOND, -60860, @Ahora), N'Granizo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Abolladuras en el techo y el capot por granizo.')), 450000.00, NULL, N'Rechazado', 0);
    SET IDENTITY_INSERT Siniestro OFF;

    -- SiniestroHistorial (4)
    SET IDENTITY_INSERT SiniestroHistorial ON;
    INSERT INTO SiniestroHistorial (Id, SiniestroId, Fecha, UsuarioId, EstadoAnterior, EstadoNuevo, Comentario) VALUES
        (1, 1, DATEADD(MILLISECOND, -61590, @Ahora), NULL, NULL, N'Aprobado', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Migrado del valor manual'))),
        (2, 2, DATEADD(MILLISECOND, -60860, @Ahora), NULL, NULL, N'Denunciado', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Denuncia del siniestro'))),
        (3, 2, DATEADD(MILLISECOND, -60850, @Ahora), NULL, N'Denunciado', N'EnEvaluacion', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Se pidio el peritaje del vehiculo.'))),
        (4, 2, DATEADD(MILLISECOND, -60840, @Ahora), NULL, N'EnEvaluacion', N'Rechazado', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'El peritaje indica que los golpes son anteriores a la poliza.')));
    SET IDENTITY_INSERT SiniestroHistorial OFF;

    -- Cuota (13): la unica de Juan Perez (contado) y las 12 de Maria Gonzalez (mensual), con la
    -- primera de cada poliza pagada. La suma da la prima.
    SET IDENTITY_INSERT Cuota ON;
    INSERT INTO Cuota (Id, PolizaId, Numero, FechaVencimiento, Importe, Estado, FechaPago, MedioPago) VALUES
        (1, 1, 1, @Hoy, 353074.15, N'Pagada', DATEADD(MILLISECOND, -60830, @Ahora), N'Transferencia'),
        (2, 2, 1, @Hoy, 12393.04, N'Pagada', DATEADD(MILLISECOND, -60820, @Ahora), N'Transferencia'),
        (3, 2, 2, DATEADD(MONTH, 1, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (4, 2, 3, DATEADD(MONTH, 2, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (5, 2, 4, DATEADD(MONTH, 3, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (6, 2, 5, DATEADD(MONTH, 4, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (7, 2, 6, DATEADD(MONTH, 5, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (8, 2, 7, DATEADD(MONTH, 6, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (9, 2, 8, DATEADD(MONTH, 7, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (10, 2, 9, DATEADD(MONTH, 8, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (11, 2, 10, DATEADD(MONTH, 9, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (12, 2, 11, DATEADD(MONTH, 10, @Hoy), 12393.04, N'Pendiente', NULL, NULL),
        (13, 2, 12, DATEADD(MONTH, 11, @Hoy), 12393.12, N'Pendiente', NULL, NULL);
    SET IDENTITY_INSERT Cuota OFF;

    -- EventoBitacora (16)
    SET IDENTITY_INSERT EventoBitacora ON;
    INSERT INTO EventoBitacora (Id, Fecha, TipoEvento, Modulo, Descripcion, Severidad) VALUES
        (1, DATEADD(MILLISECOND, -63486, @Ahora), N'Sistema', N'Integridad', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'DVV inicial de tablas sin filas: Usuario, Componente, FamiliaHijo, UsuarioComponente, Cliente, Vehiculo, Cotizacion, Poliza, PolizaVersion, Producto, TipoCobertura, FactorRiesgo, Descuento, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, PolizaVehiculo, EndosoPoliza, EventoBitacora, Idioma, Traduccion')), N'Info'),
        (2, DATEADD(MILLISECOND, -61630, @Ahora), N'Alta', N'Cliente', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Cliente #1 31163703 Perez, Juan')), N'Info'),
        (3, DATEADD(MILLISECOND, -61600, @Ahora), N'Alta', N'Cliente', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Cliente #2 37843948 Gonzalez, Maria')), N'Info'),
        (4, DATEADD(MILLISECOND, -61570, @Ahora), N'Alta', N'Cliente', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Cliente #3 20622679 Rodriguez, Carlos')), N'Info'),
        (5, DATEADD(MILLISECOND, -61533, @Ahora), N'Alta', N'Vehiculo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Vehiculo #1 AB123CD Toyota Corolla (2018) cliente=1 valor=$ 5.000.000')), N'Info'),
        (6, DATEADD(MILLISECOND, -61513, @Ahora), N'Alta', N'Vehiculo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Vehiculo #2 EF456GH Ford EcoSport (2022) cliente=1 valor=$ 10.000.000')), N'Info'),
        (7, DATEADD(MILLISECOND, -61496, @Ahora), N'Alta', N'Vehiculo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Vehiculo #3 IJ789KL Volkswagen Gol (2015) cliente=2 valor=$ 3.000.000')), N'Info'),
        (8, DATEADD(MILLISECOND, -61470, @Ahora), N'Alta', N'Vehiculo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Vehiculo #4 MN012OP Chevrolet S10 (2020) cliente=3 valor=$ 8.000.000')), N'Info'),
        (9, DATEADD(MILLISECOND, -61453, @Ahora), N'Alta', N'Vehiculo', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Alta Vehiculo #5 QR345ST Honda CG150 (2019) cliente=3 valor=$ 1.000.000')), N'Info'),
        (10, DATEADD(MILLISECOND, -61333, @Ahora), N'Alta', N'Cotizacion', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cotizacion #1 cliente=1 prod=1 cob=1 vehiculos=1 primaFinal=$ 135.850,00')), N'Info'),
        (11, DATEADD(MILLISECOND, -61280, @Ahora), N'Alta', N'Cotizacion', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cotizacion #2 cliente=3 prod=3 cob=1 vehiculos=1 primaFinal=$ 19.638,28')), N'Info'),
        (12, DATEADD(MILLISECOND, -61220, @Ahora), N'Alta', N'Cotizacion', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cotizacion #3 cliente=1 prod=1 cob=2 vehiculos=2 primaFinal=$ 353.074,15')), N'Info'),
        (13, DATEADD(MILLISECOND, -61163, @Ahora), N'Alta', N'Cotizacion', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Cotizacion #4 cliente=2 prod=1 cob=4 vehiculos=1 primaFinal=$ 148.716,56')), N'Info'),
        (14, DATEADD(MILLISECOND, -60953, @Ahora), N'Emision', N'Poliza', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision Poliza #1 POL-' + @Sello + N'-472 - prima $ 353.074,15')), N'Info'),
        (15, DATEADD(MILLISECOND, -60866, @Ahora), N'Emision', N'Poliza', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Emision Poliza #2 POL-' + @Sello + N'-859 - prima $ 148.716,56')), N'Info'),
        (16, DATEADD(MILLISECOND, 0, @Ahora), N'Sistema', N'Backup', ENCRYPTBYKEY(@Clave, CONVERT(NVARCHAR(MAX), N'Backup programado (cada 24 h) en C:\Backups\CotizadorSeguros\auto_jueves.bak')), N'Info');
    SET IDENTITY_INSERT EventoBitacora OFF;

    -- Idioma (2)
    SET IDENTITY_INSERT Idioma ON;
    INSERT INTO Idioma (Id, Codigo, Nombre, EsDefecto, FechaCreacion, Activo) VALUES
        (1, N'es', N'Español', 1, DATEADD(MILLISECOND, -60860, @Ahora), 1),
        (2, N'en', N'English', 0, DATEADD(MILLISECOND, -60513, @Ahora), 1);
    SET IDENTITY_INSERT Idioma OFF;

    -- Traduccion (2022)
    SET IDENTITY_INSERT Traduccion ON;
    INSERT INTO Traduccion (Id, IdiomaId, Clave, Texto, Modulo, FechaCreacion) VALUES
        (1, 1, N'BTN_EDITAR', N'Editar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (2, 1, N'BTN_BAJA', N'Baja', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (3, 1, N'BTN_ELIMINAR', N'Eliminar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (4, 1, N'BTN_GUARDAR_CAMBIOS', N'Guardar cambios', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (5, 1, N'BTN_CANCELAR', N'Cancelar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (6, 1, N'BTN_BUSCAR', N'Buscar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (7, 1, N'BTN_LIMPIAR', N'Limpiar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (8, 1, N'BTN_VOLVER', N'Volver', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (9, 1, N'BTN_CERRAR', N'Cerrar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (10, 1, N'BTN_ADMINISTRAR', N'Administrar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (11, 1, N'COL_NOMBRE', N'Nombre', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (12, 1, N'COL_CODIGO', N'Código', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (13, 1, N'COL_DESCRIPCION', N'Descripción', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (14, 1, N'COL_ESTADO', N'Estado', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (15, 1, N'COL_FECHA', N'Fecha', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (16, 1, N'COL_ACCIONES', N'Acciones', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (17, 1, N'LBL_SELECCIONAR', N'Seleccionar...', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (18, 1, N'LBL_TODOS', N'Todos', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (19, 1, N'LBL_SI', N'Sí', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (20, 1, N'LBL_NO', N'No', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (21, 1, N'LBL_ACTIVO', N'Activo', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (22, 1, N'LBL_INACTIVO', N'Inactivo', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (23, 1, N'CONFIRMAR_BAJA', N'¿Dar de baja este registro?', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (24, 1, N'CONFIRMAR_BAJA_DE', N'¿Dar de baja {0}?', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (25, 1, N'LBL_RESULTADOS', N'{0} resultado(s)', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (26, 1, N'LBL_BUSCAR', N'Buscar', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (27, 1, N'LBL_FORMATO_FECHA', N'AAAA/MM/DD', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (28, 1, N'LBL_ABRIR_CALENDARIO', N'Abrir calendario', N'COMUN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (29, 1, N'MENU_DASHBOARD', N'Dashboard', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (30, 1, N'MENU_CLIENTES', N'Clientes', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (31, 1, N'MENU_COTIZACIONES', N'Cotizaciones', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (32, 1, N'MENU_POLIZAS', N'Pólizas', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (33, 1, N'MENU_CATALOGOS', N'Catálogos', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (34, 1, N'MENU_PRODUCTOS', N'Productos', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (35, 1, N'MENU_COBERTURAS', N'Tipos de cobertura', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (36, 1, N'MENU_FACTORES', N'Factores de riesgo', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (37, 1, N'MENU_DESCUENTOS', N'Descuentos', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (38, 1, N'MENU_SEGURIDAD', N'Seguridad', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (39, 1, N'MENU_USUARIOS', N'Usuarios', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (40, 1, N'MENU_FAMILIAS', N'Familias', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (41, 1, N'MENU_PATENTES', N'Patentes', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (42, 1, N'MENU_BITACORA', N'Bitácora', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (43, 1, N'MENU_BACKUP', N'Backup', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (44, 1, N'MENU_IDIOMAS', N'Idiomas', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (45, 1, N'MENU_IDIOMA', N'Idioma', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (46, 1, N'MENU_USUARIO', N'Usuario', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (47, 1, N'MENU_SALIR', N'Salir', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (48, 1, N'MENU_CAMBIAR_CLAVE', N'Cambiar contraseña', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (49, 1, N'MENU_TOGGLE', N'Mostrar u ocultar el menú', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (50, 1, N'MENU_FOOTER', N'© 2026 InsurMaster. Todos los derechos reservados.', N'MENU', DATEADD(MILLISECOND, -60850, @Ahora)),
        (51, 1, N'LOGIN_TITULO', N'Iniciar sesión', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (52, 1, N'LOGIN_USUARIO', N'Usuario', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (53, 1, N'LOGIN_CONTRASENA', N'Contraseña', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (54, 1, N'LOGIN_INGRESAR', N'Ingresar', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (55, 1, N'LOGIN_SUBTITULO', N'Ingresá con tu usuario y contraseña para continuar.', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (56, 1, N'LOGIN_LEMA', N'Cotización y gestión de seguros de autos, en un solo lugar.', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (57, 1, N'LOGIN_MOSTRAR_CLAVE', N'Mostrar contraseña', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (58, 1, N'LOGIN_OCULTAR_CLAVE', N'Ocultar contraseña', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (59, 1, N'LOGIN_VAL_USUARIO', N'Usuario requerido', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (60, 1, N'LOGIN_VAL_USUARIO_FORMATO', N'Usuario inválido', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (61, 1, N'LOGIN_VAL_CONTRASENA', N'Contraseña requerida', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (62, 1, N'LOGIN_VAL_CONTRASENA_MIN', N'Mínimo 6 caracteres', N'LOGIN', DATEADD(MILLISECOND, -60850, @Ahora)),
        (63, 1, N'PATENTES_TIT', N'Patentes', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (64, 1, N'PATENTES_COL_ORIGEN', N'Origen', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (65, 1, N'PATENTES_LBL_SISTEMA', N'Sistema', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (66, 1, N'PATENTES_LBL_PROPIA', N'Propia', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (67, 1, N'PATENTES_VACIO', N'Todavía no hay patentes.', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (68, 1, N'PATENTES_TIT_EDITAR', N'Editar patente', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (69, 1, N'PATENTES_VAL_NOMBRE', N'Ingresá un nombre', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (70, 1, N'PATENTES_MSG_ACTUALIZADA', N'Patente actualizada.', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (71, 1, N'PATENTES_MSG_BAJA', N'Patente dada de baja.', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (72, 1, N'PATENTES_PH_BUSCAR', N'Código o nombre', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (73, 1, N'PATENTES_PH_NOMBRE', N'Reporte mensual', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (74, 1, N'PATENTES_SUB_FIJAS', N'Permisos que define el sistema, uno por funcionalidad. Se reparten armando familias en la pantalla Familias.', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (75, 1, N'PATENTES_COL_ASIGNADA', N'Asignada a', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (76, 1, N'PATENTES_LBL_SIN_ASIGNAR', N'Sin asignar', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (77, 1, N'PATENTES_LBL_FAMILIAS', N'Familias: {0}', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (78, 1, N'PATENTES_LBL_USUARIOS', N'Usuarios: {0}', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (79, 1, N'PATENTES_LBL_CODIGO_EN_CODIGO', N'El código no se puede cambiar: lo usa el sistema para habilitar la funcionalidad.', N'PATENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (80, 1, N'IDIOMAS_TIT', N'Idiomas', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (81, 1, N'IDIOMAS_SUB', N'Idiomas disponibles y textos de cada pantalla', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (82, 1, N'IDIOMAS_BTN_NUEVO', N'Nuevo idioma', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (83, 1, N'IDIOMAS_BTN_CREAR', N'Crear idioma', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (84, 1, N'IDIOMAS_BTN_TRADUCCIONES', N'Traducciones', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (85, 1, N'IDIOMAS_BTN_DEFECTO', N'Usar por defecto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (86, 1, N'IDIOMAS_COL_TRADUCCIONES', N'Traducciones', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (87, 1, N'IDIOMAS_LBL_DEFECTO', N'Defecto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (88, 1, N'IDIOMAS_LBL_PENDIENTES', N'{0} pendientes', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (89, 1, N'IDIOMAS_LBL_PENDIENTE', N'Pendiente', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (90, 1, N'IDIOMAS_VACIO', N'Todavía no hay idiomas.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (91, 1, N'IDIOMAS_TIT_NUEVO', N'Nuevo idioma', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (92, 1, N'IDIOMAS_TIT_EDITAR', N'Editar idioma: {0}', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (93, 1, N'IDIOMAS_CHK_DEFECTO', N'Idioma por defecto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (94, 1, N'IDIOMAS_AYUDA_COPIA', N'Al crear un idioma se copian todos los textos del idioma por defecto marcados con * para que los completes.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (95, 1, N'IDIOMAS_VAL_CODIGO', N'Ingresá un código', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (96, 1, N'IDIOMAS_VAL_CODIGO_FORMATO', N'Dos letras, o dos-dos: por ejemplo en o pt-br', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (97, 1, N'IDIOMAS_VAL_NOMBRE', N'Ingresá un nombre', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (98, 1, N'IDIOMAS_MSG_CREADO', N'Idioma creado. Se copiaron {0} traducciones marcadas con * para completar.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (99, 1, N'IDIOMAS_MSG_GUARDADO', N'Idioma guardado.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (100, 1, N'IDIOMAS_MSG_DEFECTO', N'El idioma por defecto se actualizó.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (101, 1, N'IDIOMAS_MSG_BAJA', N'Idioma dado de baja.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (102, 1, N'IDIOMAS_TIT_TRADUCCIONES', N'Traducciones', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (103, 1, N'IDIOMAS_TIT_TRADUCCIONES_DE', N'Traducciones de {0}', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (104, 1, N'IDIOMAS_BTN_NUEVA_TRAD', N'Nueva traducción', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (105, 1, N'IDIOMAS_BTN_CREAR_TRAD', N'Crear traducción', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (106, 1, N'IDIOMAS_LBL_MODULO', N'Módulo', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (107, 1, N'IDIOMAS_LBL_BUSCAR', N'Buscar', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (108, 1, N'IDIOMAS_PH_BUSCAR', N'Clave o texto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (109, 1, N'IDIOMAS_COL_CLAVE', N'Clave', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (110, 1, N'IDIOMAS_COL_TEXTO', N'Texto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (111, 1, N'IDIOMAS_TRAD_VACIO', N'No hay traducciones para mostrar.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (112, 1, N'IDIOMAS_TIT_NUEVA_TRAD', N'Nueva traducción', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (113, 1, N'IDIOMAS_TIT_EDITAR_TRAD', N'Editar traducción: {0}', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (114, 1, N'IDIOMAS_VAL_CLAVE', N'Ingresá una clave', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (115, 1, N'IDIOMAS_VAL_CLAVE_FORMATO', N'Letras, números, guión o guión bajo', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (116, 1, N'IDIOMAS_VAL_TEXTO', N'Ingresá el texto', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (117, 1, N'IDIOMAS_MSG_TRAD_GUARDADA', N'Traducción guardada.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (118, 1, N'IDIOMAS_MSG_TRAD_ELIMINADA', N'Traducción eliminada.', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (119, 1, N'IDIOMAS_CONFIRMAR_ELIMINAR', N'¿Eliminar la traducción {0}?', N'IDIOMAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (120, 1, N'COBERTURAS_TIT', N'Tipos de cobertura', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (121, 1, N'COBERTURAS_SUB', N'Alcances que puede tener una póliza', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (122, 1, N'COBERTURAS_BTN_NUEVA', N'Nueva cobertura', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (123, 1, N'COBERTURAS_BTN_CREAR', N'Crear cobertura', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (124, 1, N'COBERTURAS_COL_CATEGORIA', N'Categoría', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (125, 1, N'COBERTURAS_COL_PCT_PRIMA', N'% Prima', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (126, 1, N'COBERTURAS_COL_SUMA_ASEG', N'Suma aseg.', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (127, 1, N'COBERTURAS_COL_FRANQ', N'Franq', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (128, 1, N'COBERTURAS_VACIO', N'Sin coberturas registradas.', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (129, 1, N'COBERTURAS_TIT_NUEVA', N'Nueva cobertura', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (130, 1, N'COBERTURAS_TIT_EDITAR', N'Editar cobertura #{0}', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (131, 1, N'COBERTURAS_LBL_PCT_PRIMA', N'Porcentaje sobre prima (%)', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (132, 1, N'COBERTURAS_LBL_FRANQUICIA', N'Franquicia', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (133, 1, N'COBERTURAS_LBL_LIMITE', N'Límite de cobertura', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (134, 1, N'COBERTURAS_LBL_SUMA', N'Suma asegurada', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (135, 1, N'COBERTURAS_LBL_PRIMA_BASE', N'Prima base', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (136, 1, N'COBERTURAS_LBL_RC', N'Responsabilidad civil', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (137, 1, N'COBERTURAS_LBL_TERCEROS', N'Terceros completos', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (138, 1, N'COBERTURAS_LBL_TODO_RIESGO', N'Todo riesgo', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (139, 1, N'COBERTURAS_VAL_NOMBRE', N'Nombre requerido', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (140, 1, N'COBERTURAS_VAL_CATEGORIA', N'Categoría requerida', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (141, 1, N'COBERTURAS_VAL_PCT', N'Porcentaje requerido', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (142, 1, N'COBERTURAS_VAL_NUMERO', N'Debe ser un número válido', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (143, 1, N'COBERTURAS_VAL_PCT_RANGO', N'Entre 0 y 200', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (144, 1, N'COBERTURAS_VAL_RANGO', N'Fuera de rango', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (145, 1, N'COBERTURAS_VAL_FRANQ_SUMA', N'Franquicia mayor a la suma', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (146, 1, N'COBERTURAS_VAL_LIMITE_SUMA', N'Límite menor a la suma', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (147, 1, N'COBERTURAS_VAL_SUMA', N'Suma requerida', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (148, 1, N'COBERTURAS_VAL_SUMA_POSITIVA', N'Debe ser mayor a 0', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (149, 1, N'COBERTURAS_VAL_PRIMA', N'Prima requerida', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (150, 1, N'COBERTURAS_VAL_DESC', N'Descripción requerida', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (151, 1, N'COBERTURAS_MSG_GUARDADA', N'Cobertura guardada.', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (152, 1, N'COBERTURAS_MSG_BAJA', N'Cobertura dada de baja.', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (153, 1, N'COBERTURAS_PH_BUSCAR', N'Nombre o descripción', N'COBERTURAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (154, 1, N'PRODUCTOS_TIT', N'Productos', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (155, 1, N'PRODUCTOS_SUB', N'Planes de seguro que se pueden cotizar', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (156, 1, N'PRODUCTOS_BTN_NUEVO', N'Nuevo producto', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (157, 1, N'PRODUCTOS_BTN_CREAR', N'Crear producto', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (158, 1, N'PRODUCTOS_COL_TIPO', N'Tipo', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (159, 1, N'PRODUCTOS_COL_EDAD', N'Edad', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (160, 1, N'PRODUCTOS_COL_ANIO_MIN', N'Año mín. vehículo', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (161, 1, N'PRODUCTOS_VACIO', N'Todavía no hay productos.', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (162, 1, N'PRODUCTOS_TIT_NUEVO', N'Nuevo producto', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (163, 1, N'PRODUCTOS_TIT_EDITAR', N'Editar: {0}', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (164, 1, N'PRODUCTOS_LBL_TIPO_SEGURO', N'Tipo de seguro', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (165, 1, N'PRODUCTOS_LBL_PRIMA_BASE', N'Prima base', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (166, 1, N'PRODUCTOS_LBL_EDAD_MIN', N'Edad mínima', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (167, 1, N'PRODUCTOS_LBL_EDAD_MAX', N'Edad máxima', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (168, 1, N'PRODUCTOS_LBL_ANIO_MIN', N'Año mínimo del vehículo', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (169, 1, N'PRODUCTOS_VAL_NOMBRE', N'Ingresá un nombre', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (170, 1, N'PRODUCTOS_VAL_TIPO', N'Elegí un tipo', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (171, 1, N'PRODUCTOS_VAL_PRIMA', N'Ingresá la prima', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (172, 1, N'PRODUCTOS_VAL_PRIMA_FORMATO', N'Prima inválida', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (173, 1, N'PRODUCTOS_VAL_RANGO', N'Fuera de rango', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (174, 1, N'PRODUCTOS_VAL_REQUERIDA', N'Requerida', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (175, 1, N'PRODUCTOS_VAL_REQUERIDO', N'Requerido', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (176, 1, N'PRODUCTOS_VAL_EDAD_MIN_RANGO', N'Entre 16 y 100', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (177, 1, N'PRODUCTOS_VAL_EDAD_MIN_MAX', N'No puede superar la máxima', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (178, 1, N'PRODUCTOS_VAL_EDAD_MAX_RANGO', N'Entre 16 y 120', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (179, 1, N'PRODUCTOS_VAL_ANIO_RANGO', N'Entre 1900 y 2100', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (180, 1, N'PRODUCTOS_VAL_DESC', N'Ingresá una descripción', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (181, 1, N'PRODUCTOS_MSG_CREADO', N'Producto creado.', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (182, 1, N'PRODUCTOS_MSG_ACTUALIZADO', N'Producto actualizado.', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (183, 1, N'PRODUCTOS_MSG_BAJA', N'Producto dado de baja.', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (184, 1, N'PRODUCTOS_PH_BUSCAR', N'Nombre o descripción', N'PRODUCTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (185, 1, N'FACTORES_TIT', N'Factores de riesgo', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (186, 1, N'FACTORES_SUB', N'Multiplicadores que ajustan la prima', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (187, 1, N'FACTORES_BTN_NUEVO', N'Nuevo factor', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (188, 1, N'FACTORES_BTN_CREAR', N'Crear factor', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (189, 1, N'FACTORES_LBL_EDAD', N'Edad', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (190, 1, N'FACTORES_LBL_ZONA', N'Zona', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (191, 1, N'FACTORES_LBL_ANTIGUEDAD', N'Antigüedad del vehículo', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (192, 1, N'FACTORES_LBL_TIPO_VEHICULO', N'Tipo de vehículo', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (193, 1, N'FACTORES_LBL_ANTECEDENTES', N'Antecedentes', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (194, 1, N'FACTORES_LBL_HISTORIAL', N'Historial', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (195, 1, N'FACTORES_TIT_GRILLA', N'Factores de {0}', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (196, 1, N'FACTORES_LBL_TIPO', N'Tipo: {0}', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (197, 1, N'FACTORES_AYUDA_EDAD', N'Rango en años. Ej. "18-25", "26-35", "66+".', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (198, 1, N'FACTORES_AYUDA_ZONA', N'Código de zona. Ej. CABA, GBA, INTERIOR, RURAL.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (199, 1, N'FACTORES_AYUDA_ANTIGUEDAD', N'Rango en años del vehículo. Ej. "0-3", "4-7", "16+".', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (200, 1, N'FACTORES_AYUDA_TIPO_VEHICULO', N'Categoría del vehículo en mayúsculas. Ej. SEDAN, SUV, MOTO.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (201, 1, N'FACTORES_AYUDA_ANTECEDENTES', N'Cantidad de siniestros. Ej. "0", "1", "2", "4+".', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (202, 1, N'FACTORES_AYUDA_HISTORIAL', N'Código de historial. "LIMPIO" o "CON_OBS".', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (203, 1, N'FACTORES_COL_CLAVE', N'Clave', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (204, 1, N'FACTORES_COL_MULT', N'Mult', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (205, 1, N'FACTORES_VACIO', N'Sin factores registrados para este tipo.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (206, 1, N'FACTORES_TIT_NUEVO', N'Nuevo factor', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (207, 1, N'FACTORES_TIT_EDITAR', N'Editar: {0}', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (208, 1, N'FACTORES_LBL_MULTIPLICADOR', N'Multiplicador', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (209, 1, N'FACTORES_VAL_CLAVE', N'Ingresá una clave', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (210, 1, N'FACTORES_VAL_MULT', N'Ingresá un multiplicador', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (211, 1, N'FACTORES_VAL_NUMERO', N'Debe ser un número válido', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (212, 1, N'FACTORES_VAL_RANGO', N'Fuera de rango', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (213, 1, N'FACTORES_VAL_DECIMALES', N'Máximo 4 decimales', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (214, 1, N'FACTORES_VAL_DESC_LARGO', N'Máximo 500 caracteres', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (215, 1, N'FACTORES_TIT_MAPA', N'Mapa de zonas', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (216, 1, N'FACTORES_LBL_LEYENDA', N'Leyenda', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (217, 1, N'FACTORES_LBL_SIN_FACTOR', N'(sin factor)', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (218, 1, N'FACTORES_LBL_ZONAS_EN_MAPA', N'En el mapa', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (219, 1, N'FACTORES_LBL_MAPA_AMBA', N'Detalle: CABA y GBA', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (220, 1, N'FACTORES_LBL_ZONAS_SIN_AREA', N'Sin área en el mapa', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (221, 1, N'FACTORES_AYUDA_ZONAS_SIN_AREA', N'Se asignan por tipo de lugar (por ejemplo, rural), no por ubicación: no tienen una región propia que dibujar.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (222, 1, N'FACTORES_LBL_MAPA_MULT', N'Multiplicador:', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (223, 1, N'FACTORES_LBL_MAPA_CLIENTES', N'Clientes en zona:', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (224, 1, N'FACTORES_MSG_CREADO', N'Factor creado.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (225, 1, N'FACTORES_MSG_ACTUALIZADO', N'Factor actualizado.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (226, 1, N'FACTORES_MSG_BAJA', N'Factor dado de baja.', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (227, 1, N'FACTORES_PH_BUSCAR', N'Clave o descripción', N'FACTORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (228, 1, N'DESCUENTOS_TIT', N'Descuentos', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (229, 1, N'DESCUENTOS_SUB', N'Promociones aplicables a una cotización', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (230, 1, N'DESCUENTOS_BTN_NUEVO', N'Nuevo descuento', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (231, 1, N'DESCUENTOS_BTN_CREAR', N'Crear descuento', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (232, 1, N'DESCUENTOS_COL_TIPO', N'Tipo', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (233, 1, N'DESCUENTOS_COL_VALOR', N'Valor', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (234, 1, N'DESCUENTOS_VACIO', N'Sin descuentos registrados.', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (235, 1, N'DESCUENTOS_TIT_NUEVO', N'Nuevo descuento', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (236, 1, N'DESCUENTOS_TIT_EDITAR', N'Editar descuento #{0}', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (237, 1, N'DESCUENTOS_LBL_PORCENTAJE', N'Porcentaje', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (238, 1, N'DESCUENTOS_LBL_MONTO_FIJO', N'Monto fijo', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (239, 1, N'DESCUENTOS_LBL_ESCALONADO', N'Escalonado', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (240, 1, N'DESCUENTOS_LBL_VALOR', N'Valor (% o $)', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (241, 1, N'DESCUENTOS_LBL_VALOR_EXTRA', N'Valor extra (escalonado)', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (242, 1, N'DESCUENTOS_LBL_MONTO_MIN', N'Monto mínimo (escalonado)', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (243, 1, N'DESCUENTOS_LBL_VIGENCIA_DESDE', N'Vigencia desde', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (244, 1, N'DESCUENTOS_LBL_VIGENCIA_HASTA', N'Vigencia hasta', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (245, 1, N'DESCUENTOS_LBL_REQUIERE_APROB', N'Requiere aprobación', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (246, 1, N'DESCUENTOS_VAL_CODIGO', N'Código requerido', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (247, 1, N'DESCUENTOS_VAL_CODIGO_FORMATO', N'Código inválido: de 3 a 20 letras, números o guion bajo', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (248, 1, N'DESCUENTOS_VAL_NOMBRE', N'Nombre requerido', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (249, 1, N'DESCUENTOS_VAL_TIPO', N'Tipo requerido', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (250, 1, N'DESCUENTOS_VAL_VALOR', N'Valor requerido', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (251, 1, N'DESCUENTOS_VAL_NUMERO', N'Debe ser un número válido', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (252, 1, N'DESCUENTOS_VAL_VALOR_RANGO', N'Valor fuera de rango', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (253, 1, N'DESCUENTOS_VAL_VALOR_EXTRA_RANGO', N'Valor extra fuera de rango', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (254, 1, N'DESCUENTOS_VAL_MONTO_MIN_RANGO', N'Monto mínimo fuera de rango', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (255, 1, N'DESCUENTOS_VAL_VIGENCIA', N'Vigencia inválida', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (256, 1, N'DESCUENTOS_VAL_DESC_LARGO', N'Máximo 500 caracteres', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (257, 1, N'DESCUENTOS_MSG_GUARDADO', N'Descuento guardado.', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (258, 1, N'DESCUENTOS_MSG_BAJA', N'Descuento dado de baja.', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (259, 1, N'DESCUENTOS_PH_BUSCAR', N'Código, nombre o descripción', N'DESCUENTOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (260, 1, N'USUARIOS_TIT', N'Usuarios', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (261, 1, N'CAMBIARCLAVE_TIT', N'Cambiar contraseña', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (262, 1, N'CAMBIARCLAVE_SUB', N'Cambiá la contraseña con la que entrás al sistema.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (263, 1, N'CAMBIARCLAVE_LBL_ACTUAL', N'Contraseña actual', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (264, 1, N'CAMBIARCLAVE_LBL_NUEVA', N'Contraseña nueva', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (265, 1, N'CAMBIARCLAVE_LBL_REPETIR', N'Repetir contraseña nueva', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (266, 1, N'CAMBIARCLAVE_VAL_ACTUAL', N'Ingresá tu contraseña actual', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (267, 1, N'CAMBIARCLAVE_VAL_REPETIR', N'Repetí la contraseña nueva', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (268, 1, N'CAMBIARCLAVE_VAL_COINCIDEN', N'Las contraseñas no coinciden', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (269, 1, N'CAMBIARCLAVE_BTN_GUARDAR', N'Cambiar contraseña', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (270, 1, N'CAMBIARCLAVE_MSG_OK', N'Contraseña cambiada. La próxima vez entrá con la nueva.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (271, 1, N'USUARIOS_SUB', N'Acceso al sistema y permisos asignados', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (272, 1, N'USUARIOS_BTN_NUEVO', N'Nuevo usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (273, 1, N'USUARIOS_BTN_CREAR', N'Crear usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (274, 1, N'USUARIOS_BTN_DESBLOQUEAR', N'Desbloquear', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (275, 1, N'USUARIOS_COL_USUARIO', N'Usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (276, 1, N'USUARIOS_COL_ASIGNACIONES', N'Asignaciones', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (277, 1, N'USUARIOS_COL_ULTIMO_ACCESO', N'Último acceso', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (278, 1, N'USUARIOS_LBL_BLOQUEADO', N'Bloqueado', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (279, 1, N'USUARIOS_LBL_SIN_ASIGNAR', N'Sin asignar', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (280, 1, N'USUARIOS_VACIO', N'Todavía no hay usuarios.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (281, 1, N'USUARIOS_TIT_NUEVO', N'Nuevo usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (282, 1, N'USUARIOS_TIT_EDITAR', N'Editar: {0}', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (283, 1, N'USUARIOS_LBL_USUARIO', N'Nombre de usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (284, 1, N'USUARIOS_LBL_EMAIL', N'Email', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (285, 1, N'USUARIOS_LBL_CONTRASENA', N'Contraseña', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (286, 1, N'USUARIOS_LBL_AYUDA_CONTRASENA', N'Mínimo 8, con mayúscula, minúscula, número y símbolo.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (287, 1, N'USUARIOS_LBL_AYUDA_CONTRASENA_EDITAR', N'Dejala vacía para no cambiarla.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (288, 1, N'USUARIOS_VAL_USUARIO', N'Ingresá un usuario', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (289, 1, N'USUARIOS_VAL_USUARIO_FORMATO', N'Entre 3 y 50 caracteres, sin espacios', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (290, 1, N'USUARIOS_VAL_EMAIL', N'Ingresá un email', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (291, 1, N'USUARIOS_VAL_EMAIL_FORMATO', N'Email inválido', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (292, 1, N'USUARIOS_VAL_CONTRASENA', N'Ingresá una contraseña', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (293, 1, N'USUARIOS_VAL_CONTRASENA_POLITICA', N'No cumple la política de contraseñas', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (294, 1, N'USUARIOS_MSG_ACTUALIZADO', N'Usuario actualizado.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (295, 1, N'USUARIOS_MSG_CREADO', N'Usuario creado.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (296, 1, N'USUARIOS_MSG_DESBLOQUEADO', N'Usuario desbloqueado.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (297, 1, N'USUARIOS_MSG_BAJA', N'Usuario dado de baja.', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (298, 1, N'USUARIOS_PH_BUSCAR', N'Usuario o email', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (299, 1, N'USUARIOS_LBL_FILTRO_FAMILIA', N'Familia asignada', N'USUARIOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (300, 1, N'FAMILIAS_TIT', N'Familias', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (301, 1, N'FAMILIAS_SUB', N'Agrupan patentes y otras familias', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (302, 1, N'FAMILIAS_BTN_NUEVA', N'Nueva familia', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (303, 1, N'FAMILIAS_BTN_CREAR', N'Crear familia', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (304, 1, N'FAMILIAS_COL_FAMILIA', N'Familia', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (305, 1, N'FAMILIAS_COL_CONTENIDO', N'Contenido', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (306, 1, N'FAMILIAS_COL_ORIGEN', N'Origen', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (307, 1, N'FAMILIAS_LBL_COMPONENTES', N'{0} componentes', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (308, 1, N'FAMILIAS_LBL_PERMISOS', N'{0} permisos', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (309, 1, N'FAMILIAS_LBL_SISTEMA', N'Sistema', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (310, 1, N'FAMILIAS_LBL_PROPIA', N'Propia', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (311, 1, N'FAMILIAS_VACIO', N'Todavía no hay familias.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (312, 1, N'FAMILIAS_TIT_NUEVA', N'Nueva familia', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (313, 1, N'FAMILIAS_TIT_EDITAR', N'Editar: {0}', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (314, 1, N'FAMILIAS_VAL_NOMBRE', N'Ingresá un nombre', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (315, 1, N'FAMILIAS_LBL_PATENTES', N'Patentes', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (316, 1, N'FAMILIAS_LBL_SIN_FAMILIAS', N'No hay otras familias disponibles.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (317, 1, N'FAMILIAS_LBL_PERMISOS_OTORGA', N'Permisos que otorga', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (318, 1, N'FAMILIAS_LBL_SIN_PERMISOS', N'Todavía no otorga ninguno.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (319, 1, N'FAMILIAS_MSG_ACTUALIZADA', N'Familia actualizada.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (320, 1, N'FAMILIAS_MSG_CREADA', N'Familia creada. Editala para asignarle permisos.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (321, 1, N'FAMILIAS_MSG_BAJA', N'Familia dada de baja.', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (322, 1, N'FAMILIAS_PH_NOMBRE', N'Auditor', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (323, 1, N'FAMILIAS_PH_BUSCAR', N'Nombre de familia o código de permiso', N'FAMILIAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (324, 1, N'BITACORA_TIT', N'Bitácora del sistema', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (325, 1, N'BITACORA_LBL_FILTROS', N'Filtros', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (326, 1, N'BITACORA_LBL_DESDE', N'Desde', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (327, 1, N'BITACORA_LBL_HASTA', N'Hasta (exclusivo)', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (328, 1, N'BITACORA_VAL_RANGO', N'Rango de fechas inválido', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (329, 1, N'BITACORA_LBL_SEVERIDAD', N'Severidad', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (330, 1, N'BITACORA_LBL_TODAS', N'(todas)', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (331, 1, N'BITACORA_LBL_TIPO_EVENTO', N'Tipo evento', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (332, 1, N'BITACORA_LBL_TODOS', N'(todos)', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (333, 1, N'BITACORA_LBL_MODULO', N'Módulo', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (334, 1, N'BITACORA_LBL_USUARIO_ID', N'Usuario (id)', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (335, 1, N'BITACORA_VAL_USUARIO_ID', N'Id inválido', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (336, 1, N'BITACORA_BTN_FILTRAR', N'Filtrar', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (337, 1, N'BITACORA_LBL_EVENTOS', N'Eventos', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (338, 1, N'BITACORA_LBL_TOTAL', N'{0} evento(s) - página {1}', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (339, 1, N'BITACORA_COL_TIPO', N'Tipo', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (340, 1, N'BITACORA_COL_USUARIO', N'Usuario', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (341, 1, N'BITACORA_COL_IP', N'IP', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (342, 1, N'BITACORA_VACIO', N'Sin eventos para los filtros aplicados.', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (343, 1, N'BITACORA_LBL_EXPORTAR', N'Exportar a PDF', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (344, 1, N'BITACORA_LBL_DIAS', N'Últimos días', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (345, 1, N'BITACORA_AYUDA_DIAS', N'Descarga todos los eventos de los últimos días indicados, contando hoy (1 = solo hoy, máximo 365).', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (346, 1, N'BITACORA_BTN_PDF', N'Descargar PDF', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (347, 1, N'BITACORA_VAL_DIAS', N'Ingresá una cantidad de días entre 1 y 365.', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (348, 1, N'BITACORA_PDF_TITULO', N'Bitácora del sistema', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (349, 1, N'BITACORA_PDF_RANGO', N'Últimos {0} día(s): del {1} al {2}', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (350, 1, N'BITACORA_PDF_TOTAL', N'{0} evento(s)', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (351, 1, N'BITACORA_PDF_GENERADO', N'Generado por {0}', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (352, 1, N'BITACORA_PDF_TRUNCADO', N'Se muestran los {0} eventos más recientes. Pedí menos días para ver el resto.', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (353, 1, N'BITACORA_PDF_PIE', N'InsurMaster · Bitácora del sistema · Generado el {0}', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (354, 1, N'BITACORA_PDF_PAGINA', N'Página {0} de {1}', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (355, 1, N'BACKUP_TIT', N'Backup y restore', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (356, 1, N'BACKUP_LBL_DIRECTORIO', N'Carpeta destino', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (357, 1, N'BACKUP_VAL_RUTA', N'Ruta requerida', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (358, 1, N'BACKUP_VAL_RUTA_FORMATO', N'Ruta inválida', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (359, 1, N'BACKUP_BTN_EJECUTAR', N'Ejecutar backup', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (360, 1, N'BACKUP_CONFIRMAR_BACKUP', N'¿Ejecutar un backup ahora?', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (361, 1, N'BACKUP_LBL_HISTORIAL', N'Historial', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (362, 1, N'BACKUP_BTN_REFRESCAR', N'Refrescar', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (363, 1, N'BACKUP_COL_TIPO', N'Tipo', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (364, 1, N'BACKUP_COL_TAMANO', N'Tamaño', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (365, 1, N'BACKUP_COL_ARCHIVO', N'Archivo', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (366, 1, N'BACKUP_COL_USUARIO', N'Usuario', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (367, 1, N'BACKUP_BTN_RESTAURAR', N'Restaurar', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (368, 1, N'BACKUP_CONFIRMAR_RESTORE', N'Esto reemplaza la base actual con este backup y desconecta a todos los usuarios. Esta acción no se puede deshacer. ¿Continuar?', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (369, 1, N'BACKUP_VACIO', N'Sin backups.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (370, 1, N'BACKUP_MSG_OK', N'Backup OK en: {0}', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (371, 1, N'BACKUP_MSG_ERROR', N'Error: {0}', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (372, 1, N'BACKUP_MSG_RESTORE_OK', N'Restore OK desde: {0}. Se recomienda cerrar sesión y volver a entrar.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (373, 1, N'BACKUP_MSG_RESTORE_ERROR', N'Error en restore: {0}', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (374, 1, N'BACKUP_MSG_LISTAR_ERROR', N'Error listando backups: {0}', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (375, 1, N'BACKUP_LBL_ULTIMO', N'Último backup: {0} ({1}).', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (376, 1, N'BACKUP_LBL_SIN_BACKUPS', N'Todavía no se hizo ningún backup.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (377, 1, N'BACKUP_LBL_PROXIMO', N'Próximo backup automático: {0} (hay uno como mínimo cada 24 h).', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (378, 1, N'BACKUP_LBL_PROXIMO_YA', N'El backup automático se hace en la próxima revisión (dentro de la hora).', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (379, 1, N'BACKUP_HACE_MENOS_MINUTO', N'hace menos de un minuto', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (380, 1, N'BACKUP_HACE_MINUTOS', N'hace {0} minuto(s)', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (381, 1, N'BACKUP_HACE_HORAS', N'hace {0} hora(s)', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (382, 1, N'BACKUP_HACE_DIAS', N'hace {0} día(s)', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (383, 1, N'BACKUP_MSG_AUTO_OK', N'Backup automático realizado en: {0}. El backup anterior se había hecho {1}.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (384, 1, N'BACKUP_MSG_AUTO_PRIMERO', N'Backup automático realizado en: {0}. Es el primer backup registrado.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (385, 1, N'BACKUP_MSG_AUTO_SALTEADO', N'No se hizo backup al iniciar sesión: el último es de {0} y se hace como máximo uno cada {1} minutos.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (386, 1, N'BACKUP_LBL_INTERVALO_LOGIN', N'Backup al iniciar sesión: como máximo uno cada', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (387, 1, N'BACKUP_LBL_MINUTOS', N'minutos', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (388, 1, N'BACKUP_AYUDA_INTERVALO_LOGIN', N'0 = en todos los inicios de sesión. Los backups automáticos rotan sobre 7 archivos, uno por día de la semana (auto_lunes.bak … auto_domingo.bak): cada uno guarda el último backup de ese día. Los backups manuales no se pisan.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (389, 1, N'BACKUP_BTN_GUARDAR_INTERVALO', N'Guardar', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (390, 1, N'BACKUP_MSG_INTERVALO_OK', N'Intervalo guardado: como máximo un backup de inicio de sesión cada {0} minutos.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (391, 1, N'BACKUP_VAL_INTERVALO', N'Ingresá un número de minutos entre 0 y 1440.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (392, 1, N'BACKUP_MSG_AUTO_OK_USUARIO', N'Se hizo un backup automático de la base. El anterior se había hecho {0}.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (393, 1, N'BACKUP_MSG_AUTO_PRIMERO_USUARIO', N'Se hizo un backup automático de la base (el primero registrado).', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (394, 1, N'BACKUP_MSG_AUTO_ERROR_USUARIO', N'No se pudo hacer el backup automático de la base. Avisale al webmaster.', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (395, 1, N'BACKUP_MSG_AUTO_ERROR', N'No se pudo hacer el backup automático: {0}', N'BACKUP', DATEADD(MILLISECOND, -60850, @Ahora)),
        (396, 1, N'DASHBOARD_TIT', N'Dashboard', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (397, 1, N'DASHBOARD_LBL_BIENVENIDO', N'Bienvenido', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (398, 1, N'DASHBOARD_LBL_INTEGRIDAD', N'Integridad comprometida', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (399, 1, N'DASHBOARD_COL_DONDE', N'Dónde', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (400, 1, N'DASHBOARD_COL_QUE_PASO', N'Qué pasó', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (401, 1, N'DASHBOARD_LBL_DETALLE', N'Detalle técnico', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (402, 1, N'DASHBOARD_BTN_ACEPTAR', N'Aceptar cambios', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (403, 1, N'DASHBOARD_CONFIRMAR_ACEPTAR', N'¿Aceptar los datos actuales como correctos?', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (404, 1, N'DASHBOARD_LBL_CLIENTES_DESC', N'ABM y consulta de clientes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (405, 1, N'DASHBOARD_LBL_COTIZACIONES_DESC', N'Generar cotizaciones (individuales o de flota) y consultar las existentes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (406, 1, N'DASHBOARD_BTN_VER_COTIZACIONES', N'Ver cotizaciones', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (407, 1, N'DASHBOARD_GRAF_MES', N'Cotizaciones y pólizas emitidas por mes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (408, 1, N'DASHBOARD_GRAF_MES_COT', N'Cotizaciones por mes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (409, 1, N'DASHBOARD_GRAF_MES_POL', N'Pólizas emitidas por mes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (410, 1, N'DASHBOARD_GRAF_MES_SUB', N'Últimos {0} meses', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (411, 1, N'DASHBOARD_GRAF_ZONA', N'Clientes por zona', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (412, 1, N'DASHBOARD_GRAF_ZONA_SUB', N'Clientes activos', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (413, 1, N'DASHBOARD_LBL_POLIZAS_EMITIDAS', N'Pólizas emitidas', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (414, 1, N'DASHBOARD_LBL_SIN_ZONA', N'Sin zona', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (415, 1, N'DASHBOARD_VER_DATOS', N'Ver datos en tabla', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (416, 1, N'DASHBOARD_COL_MES', N'Mes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (417, 1, N'DASHBOARD_KPI_CLIENTES', N'Clientes activos', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (418, 1, N'DASHBOARD_KPI_COTIZACIONES', N'Cotizaciones vigentes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (419, 1, N'DASHBOARD_KPI_POLIZAS', N'Pólizas vigentes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (420, 1, N'DASHBOARD_KPI_PRIMA', N'Prima de pólizas vigentes', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (421, 1, N'DASHBOARD_KPI_BACKUP', N'Último backup', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (422, 1, N'DASHBOARD_LBL_ACCESOS', N'Accesos rápidos', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (423, 1, N'DASHBOARD_LBL_ACTIVIDAD', N'Actividad reciente', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (424, 1, N'DASHBOARD_BTN_VER_BITACORA', N'Ver bitácora completa', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (425, 1, N'DASHBOARD_LBL_POLIZAS_DESC', N'Emitir, endosar y consultar pólizas', N'DASHBOARD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (426, 1, N'ERROR_TIT', N'Error - InsurMaster', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (427, 1, N'ERROR_LBL_TITULO', N'Ha ocurrido un error', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (428, 1, N'ERROR_MSG_DEFAULT', N'Por favor, intente nuevamente.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (429, 1, N'ERROR_MSG_CARACTERES', N'Alguno de los datos tiene caracteres no permitidos (por ejemplo, < o >). Volvé atrás, corregilo e intentá de nuevo.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (430, 1, N'ERROR_MSG_ARCHIVO_GRANDE', N'El archivo es demasiado grande: el máximo es 4 MB.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (431, 1, N'ERROR_MSG_DATO_LARGO', N'Alguno de los datos es demasiado largo. Acortalo e intentá de nuevo.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (432, 1, N'ERROR_MSG_INESPERADO', N'Ocurrio un error inesperado. Por favor, intente nuevamente.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (433, 1, N'ERROR_BTN_INICIO', N'Volver al inicio', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (434, 1, N'NOENCONTRADO_TIT', N'Página no encontrada - InsurMaster', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (435, 1, N'NOENCONTRADO_LBL_TITULO', N'Página no encontrada', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (436, 1, N'NOENCONTRADO_MSG', N'La dirección que ingresaste no existe o fue movida.', N'ERROR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (437, 1, N'MANTENIMIENTO_TIT', N'Sistema en mantenimiento', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (438, 1, N'MANTENIMIENTO_SUB', N'El servicio no está disponible en este momento.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (439, 1, N'MANTENIMIENTO_LBL_DETECTADO', N'Qué se detectó', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (440, 1, N'MANTENIMIENTO_COL_DONDE', N'Dónde', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (441, 1, N'MANTENIMIENTO_COL_QUE_PASO', N'Qué pasó', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (442, 1, N'MANTENIMIENTO_LBL_RECALCULAR', N'Recalcular dígito verificador', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (443, 1, N'MANTENIMIENTO_LBL_RECALCULAR_DESC', N'Aceptar los datos actuales como correctos.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (444, 1, N'MANTENIMIENTO_BTN_RECALCULAR', N'Recalcular', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (445, 1, N'MANTENIMIENTO_CONFIRMAR_RECALCULAR', N'¿Aceptar los datos actuales como correctos?', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (446, 1, N'MANTENIMIENTO_LBL_RESTAURAR', N'Restaurar desde backup', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (447, 1, N'MANTENIMIENTO_COL_TIPO', N'Tipo', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (448, 1, N'MANTENIMIENTO_COL_TAMANO', N'Tamaño', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (449, 1, N'MANTENIMIENTO_COL_ARCHIVO', N'Archivo', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (450, 1, N'MANTENIMIENTO_BTN_RESTAURAR', N'Restaurar', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (451, 1, N'MANTENIMIENTO_CONFIRMAR_RESTORE', N'Esto reemplaza la base actual con este backup y desconecta a todos los usuarios. Esta acción no se puede deshacer. ¿Continuar?', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (452, 1, N'MANTENIMIENTO_VACIO', N'Sin backups disponibles.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (453, 1, N'MANTENIMIENTO_BTN_CERRAR_SESION', N'Cerrar sesión', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (454, 1, N'MANTENIMIENTO_MSG_RECALCULO_PENDIENTE', N'Se recalculó el baseline pero aún hay inconsistencias.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (455, 1, N'MANTENIMIENTO_MSG_RESTORE_PENDIENTE', N'Restore ejecutado pero aun hay inconsistencias.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (456, 1, N'MANTENIMIENTO_MSG_RESTORE_ERROR', N'Error en restore: {0}', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (457, 1, N'MANTENIMIENTO_MSG_LISTAR_ERROR', N'No se pudieron listar los backups: {0}', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60850, @Ahora)),
        (458, 1, N'CLIENTES_TIT', N'Clientes', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (459, 1, N'CLIENTES_SUB', N'Titulares de pólizas y cotizaciones', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (460, 1, N'CLIENTES_BTN_NUEVO', N'Nuevo cliente', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (461, 1, N'CLIENTES_BTN_CREAR', N'Crear cliente', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (462, 1, N'CLIENTES_BTN_VEHICULOS', N'Vehículos', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (463, 1, N'CLIENTES_BTN_RENAPER', N'Consultar RENAPER', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (464, 1, N'CLIENTES_BTN_EXPORTAR', N'Exportar XML', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (465, 1, N'CLIENTES_CONFIRMAR_EXPORTAR_TODOS', N'No hay ningún filtro aplicado: vas a exportar todos los clientes. ¿Continuar?', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (466, 1, N'CLIENTES_BTN_IMPORTAR', N'Importar XML', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (467, 1, N'CLIENTES_BTN_CONFIRMAR_IMPORTAR', N'Importar', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (468, 1, N'CLIENTES_TIT_IMPORTAR', N'Importar clientes', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (469, 1, N'CLIENTES_LBL_ARCHIVO_XML', N'Archivo XML', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (470, 1, N'CLIENTES_MSG_IMPORTAR_SIN_ARCHIVO', N'Seleccioná un archivo XML.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (471, 1, N'CLIENTES_MSG_IMPORTADOS', N'Se importaron {0} clientes.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (472, 1, N'CLIENTES_COL_DNI', N'DNI', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (473, 1, N'CLIENTES_COL_EDAD', N'Edad', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (474, 1, N'CLIENTES_COL_EMAIL', N'Email', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (475, 1, N'CLIENTES_COL_ACCIONES', N'Acciones', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (476, 1, N'CLIENTES_VACIO', N'Sin clientes registrados.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (477, 1, N'CLIENTES_TIT_NUEVO', N'Nuevo cliente', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (478, 1, N'CLIENTES_TIT_EDITAR', N'Editar cliente #{0}', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (479, 1, N'CLIENTES_LBL_APELLIDO', N'Apellido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (480, 1, N'CLIENTES_LBL_FECHA_NAC', N'Fecha de nacimiento', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (481, 1, N'CLIENTES_LBL_TELEFONO', N'Teléfono', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (482, 1, N'CLIENTES_LBL_DIRECCION', N'Dirección', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (483, 1, N'CLIENTES_LBL_ZONA', N'Zona', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (484, 1, N'CLIENTES_LBL_SELECCIONE_ZONA', N'Seleccione una zona', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (485, 1, N'CLIENTES_LBL_SINIESTROS', N'Cantidad de siniestros', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (486, 1, N'CLIENTES_LBL_ANTECEDENTES', N'Antecedentes negativos', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (487, 1, N'CLIENTES_LBL_APROBACION', N'Requiere aprobación especial', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (488, 1, N'CLIENTES_VAL_DNI', N'DNI requerido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (489, 1, N'CLIENTES_VAL_DNI_FORMATO', N'DNI inválido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (490, 1, N'CLIENTES_VAL_NOMBRE', N'Nombre requerido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (491, 1, N'CLIENTES_VAL_NOMBRE_FORMATO', N'Nombre inválido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (492, 1, N'CLIENTES_VAL_APELLIDO', N'Apellido requerido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (493, 1, N'CLIENTES_VAL_APELLIDO_FORMATO', N'Apellido inválido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (494, 1, N'CLIENTES_VAL_FECHA_NAC', N'Fecha requerida', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (495, 1, N'CLIENTES_VAL_EDAD', N'Edad entre 18 y 120 años', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (496, 1, N'CLIENTES_VAL_EMAIL_FORMATO', N'Email inválido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (497, 1, N'CLIENTES_VAL_TELEFONO_FORMATO', N'Teléfono inválido', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (498, 1, N'CLIENTES_VAL_SINIESTROS', N'Entre 0 y 100', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (499, 1, N'CLIENTES_MSG_GUARDADO', N'Cliente guardado.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (500, 1, N'CLIENTES_MSG_BAJA', N'Cliente dado de baja.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora));
    INSERT INTO Traduccion (Id, IdiomaId, Clave, Texto, Modulo, FechaCreacion) VALUES
        (501, 1, N'CLIENTES_MSG_RENAPER_SIN_DNI', N'Ingresá el DNI para consultar.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (502, 1, N'CLIENTES_MSG_RENAPER_NO_ENCONTRADO', N'El DNI no figura en el padrón.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (503, 1, N'CLIENTES_MSG_RENAPER_FALLECIDO', N'El titular figura como fallecido.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (504, 1, N'CLIENTES_MSG_RENAPER_VERIFICADO', N'Identidad verificada.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (505, 1, N'CLIENTES_MSG_RENAPER_NO_DISPONIBLE', N'El servicio de consulta no está disponible.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (506, 1, N'CLIENTES_MSG_SIN_VALIDAR_NO_ENCONTRADO', N'Queda sin validar porque el DNI no figura en el padrón: no se le va a poder cotizar.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (507, 1, N'CLIENTES_MSG_SIN_VALIDAR_FALLECIDO', N'Queda sin validar porque el titular figura como fallecido: no se le va a poder cotizar.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (508, 1, N'CLIENTES_MSG_SIN_VALIDAR_SIN_SERVICIO', N'Queda sin validar porque el servicio de identidad no respondió. Editalo y guardalo de nuevo para reintentar.', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (509, 1, N'CLIENTES_PH_BUSCAR', N'Apellido, nombre, DNI o email', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (510, 1, N'CLIENTES_LBL_FILTRO_VALIDADO', N'Validado RENAPER', N'CLIENTES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (511, 1, N'VEHICULOS_TIT', N'Vehículos', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (512, 1, N'VEHICULOS_SUB', N'Unidades aseguradas por cliente', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (513, 1, N'VEHICULOS_BTN_NUEVO', N'Nuevo vehículo', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (514, 1, N'VEHICULOS_BTN_CREAR', N'Crear vehículo', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (515, 1, N'VEHICULOS_COL_PATENTE', N'Patente', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (516, 1, N'VEHICULOS_COL_TIPO', N'Tipo', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (517, 1, N'VEHICULOS_COL_VALOR', N'Valor aseg.', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (518, 1, N'VEHICULOS_COL_ACCIONES', N'Acciones', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (519, 1, N'VEHICULOS_VACIO', N'Sin vehículos para este cliente.', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (520, 1, N'VEHICULOS_TIT_NUEVO', N'Nuevo vehículo', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (521, 1, N'VEHICULOS_TIT_EDITAR', N'Editar vehículo #{0}', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (522, 1, N'VEHICULOS_LBL_MARCA', N'Marca', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (523, 1, N'VEHICULOS_LBL_MODELO', N'Modelo', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (524, 1, N'VEHICULOS_LBL_ANIO', N'Año de fabricación', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (525, 1, N'VEHICULOS_LBL_MOTOR', N'Número de motor', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (526, 1, N'VEHICULOS_LBL_CHASIS', N'Número de chasis', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (527, 1, N'VEHICULOS_LBL_VALOR_MERCADO', N'Valor de mercado', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (528, 1, N'VEHICULOS_VAL_PATENTE', N'Patente requerida', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (529, 1, N'VEHICULOS_VAL_PATENTE_FORMATO', N'Patente inválida', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (530, 1, N'VEHICULOS_VAL_MARCA', N'Marca requerida', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (531, 1, N'VEHICULOS_VAL_MARCA_FORMATO', N'Marca inválida', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (532, 1, N'VEHICULOS_VAL_MODELO', N'Modelo requerido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (533, 1, N'VEHICULOS_VAL_MODELO_FORMATO', N'Modelo inválido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (534, 1, N'VEHICULOS_VAL_ANIO', N'Año requerido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (535, 1, N'VEHICULOS_VAL_ANIO_RANGO', N'Año fuera de rango (1950 al próximo)', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (536, 1, N'VEHICULOS_VAL_MOTOR_FORMATO', N'Motor inválido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (537, 1, N'VEHICULOS_VAL_CHASIS_FORMATO', N'Chasis inválido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (538, 1, N'VEHICULOS_VAL_VALOR', N'Valor de mercado requerido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (539, 1, N'VEHICULOS_VAL_VALOR_NUMERO', N'Debe ser un número válido', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (540, 1, N'VEHICULOS_VAL_VALOR_MAYOR', N'Debe ser mayor a 0', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (541, 1, N'VEHICULOS_MSG_GUARDADO', N'Vehículo guardado.', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (542, 1, N'VEHICULOS_MSG_BAJA', N'Vehículo dado de baja.', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (543, 1, N'VEHICULOS_PH_BUSCAR', N'Patente, marca, modelo, motor o chasis', N'VEHICULOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (544, 1, N'COTIZACIONES_TIT', N'Cotizaciones', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (545, 1, N'COTIZACIONES_BTN_NUEVA', N'Nueva cotización', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (546, 1, N'COTIZACIONES_COL_NUMERO', N'Número', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (547, 1, N'COTIZACIONES_COL_CLIENTE', N'Cliente', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (548, 1, N'COTIZACIONES_COL_PRODUCTO', N'Producto', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (549, 1, N'COTIZACIONES_COL_VIGENTE', N'Vigente hasta', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (550, 1, N'COTIZACIONES_COL_PRIMA', N'Prima', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (551, 1, N'COTIZACIONES_BTN_EMITIR', N'Emitir', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (552, 1, N'COTIZACIONES_VACIO', N'Sin cotizaciones.', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (553, 1, N'COTIZACIONES_EST_ACTIVA', N'Activa', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (554, 1, N'COTIZACIONES_EST_CONVERTIDA', N'Convertida', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (555, 1, N'COTIZACIONES_EST_VENCIDA', N'Vencida', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (556, 1, N'COTIZACIONES_EST_CANCELADA', N'Cancelada', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (557, 1, N'COTIZACIONES_PH_BUSCAR', N'Número, cliente o producto', N'COTIZACIONES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (558, 1, N'POLIZAS_TIT', N'Pólizas', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (559, 1, N'POLIZAS_TIT_EMITIR', N'Emitir póliza', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (560, 1, N'POLIZAS_LBL_COTIZACION', N'Cotización', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (561, 1, N'POLIZAS_LBL_FORMA_PAGO', N'Forma de pago', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (562, 1, N'POLIZAS_VAL_FORMA_PAGO', N'Seleccioná una forma de pago', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (563, 1, N'POLIZAS_LBL_LISTADO', N'Listado', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (564, 1, N'POLIZAS_COL_NUMERO', N'Número', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (565, 1, N'POLIZAS_COL_CLIENTE', N'Cliente', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (566, 1, N'POLIZAS_COL_PRODUCTO', N'Producto', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (567, 1, N'POLIZAS_COL_PRIMA', N'Prima', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (568, 1, N'POLIZAS_COL_INICIO', N'Inicio', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (569, 1, N'POLIZAS_COL_FIN', N'Fin', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (570, 1, N'POLIZAS_COL_ACCIONES', N'Acciones', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (571, 1, N'POLIZAS_BTN_DETALLE', N'Detalle', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (572, 1, N'POLIZAS_VACIO', N'Sin pólizas emitidas.', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (573, 1, N'POLIZAS_MSG_COT_NO_ENCONTRADA', N'Cotización no encontrada', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (574, 1, N'POLIZAS_MSG_EMITIDA', N'Póliza {0} emitida.', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (575, 1, N'POLIZAS_PH_BUSCAR', N'Número, cliente o producto', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (576, 1, N'POLIZAS_LBL_FILTRO_VIGENTE_AL', N'Vigente al', N'POLIZAS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (577, 1, N'POLIZADETALLE_TIT', N'Detalle de póliza', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (578, 1, N'POLIZADETALLE_LBL_POLIZA', N'Póliza', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (579, 1, N'POLIZADETALLE_LBL_INFORMACION', N'Información', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (580, 1, N'POLIZADETALLE_COL_COBERTURA', N'Cobertura', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (581, 1, N'POLIZADETALLE_COL_VIGENCIA', N'Vigencia', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (582, 1, N'POLIZADETALLE_COL_VEHICULO', N'Vehículo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (583, 1, N'POLIZADETALLE_LBL_VEH_ACTIVO', N'Activo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (584, 1, N'POLIZADETALLE_LBL_VEH_BAJA', N'Baja {0}', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (585, 1, N'POLIZADETALLE_BTN_BAJA_VEH', N'Dar de baja', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (586, 1, N'POLIZADETALLE_CONFIRMAR_BAJA_VEH', N'¿Dar de baja este vehículo de la flota?', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (587, 1, N'POLIZADETALLE_LBL_DOCUMENTO', N'Documento', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (588, 1, N'POLIZADETALLE_BTN_PDF', N'Descargar PDF', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (589, 1, N'POLIZADETALLE_END_SUSPENDER', N'Suspender / Reactivar', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (590, 1, N'POLIZADETALLE_LBL_MOTIVO_SUSP', N'Motivo (suspensión)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (591, 1, N'POLIZADETALLE_VAL_MOTIVO', N'Indicá el motivo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (592, 1, N'POLIZADETALLE_BTN_SUSPENDER', N'Suspender', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (593, 1, N'POLIZADETALLE_BTN_REACTIVAR', N'Reactivar', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (594, 1, N'POLIZADETALLE_BTN_CAMBIAR_COB', N'Cambiar cobertura', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (595, 1, N'POLIZADETALLE_VAL_COBERTURA', N'Seleccioná una cobertura', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (596, 1, N'POLIZADETALLE_BTN_RENOVAR', N'Renovar', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (597, 1, N'POLIZADETALLE_LBL_MESES', N'Meses adicionales', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (598, 1, N'POLIZADETALLE_VAL_MESES', N'Ingresá los meses', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (599, 1, N'POLIZADETALLE_VAL_MESES_RANGO', N'Entre 1 y 24 meses', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (600, 1, N'POLIZADETALLE_LBL_PRIMA_ANUAL', N'Prima anual', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (601, 1, N'POLIZADETALLE_LBL_TOTAL_PERIODO', N'Total del período ({0} meses)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (602, 1, N'POLIZADETALLE_LBL_PRIMA_AUTO', N'La prima del vehículo la calcula el sistema con el producto, la cobertura y los factores de la póliza.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (603, 1, N'POLIZADETALLE_END_ALTA_VEH', N'Alta de vehículo en flota', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (604, 1, N'POLIZADETALLE_VAL_VEHICULO', N'Seleccioná un vehículo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (605, 1, N'POLIZADETALLE_BTN_AGREGAR_VEH', N'Agregar vehículo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (606, 1, N'POLIZADETALLE_BTN_CANCELAR_POL', N'Cancelar póliza', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (607, 1, N'POLIZADETALLE_LBL_MOTIVO_CANC', N'Motivo (obligatorio)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (608, 1, N'POLIZADETALLE_CONFIRMAR_CANCELAR', N'¿Confirmás cancelar definitivamente esta póliza?', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (609, 1, N'POLIZADETALLE_LBL_VERSIONES', N'Historial de versiones', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (610, 1, N'POLIZADETALLE_COL_REV', N'Rev', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (611, 1, N'POLIZADETALLE_COL_ENDOSO', N'Endoso', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (612, 1, N'POLIZADETALLE_COL_AJUSTE', N'Ajuste', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (613, 1, N'POLIZADETALLE_COL_MOTIVO', N'Motivo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (614, 1, N'POLIZADETALLE_VERSIONES_VACIO', N'Sin versiones.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (615, 1, N'POLIZADETALLE_LBL_ENDOSOS', N'Historial de endosos', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (616, 1, N'POLIZADETALLE_COL_ANTES', N'Antes', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (617, 1, N'POLIZADETALLE_COL_DESPUES', N'Después', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (618, 1, N'POLIZADETALLE_COL_REVERTIDO', N'Revertido', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (619, 1, N'POLIZADETALLE_ENDOSOS_VACIO', N'Sin endosos registrados.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (620, 1, N'POLIZADETALLE_MSG_VEH_BAJA', N'Vehículo dado de baja en la póliza.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (621, 1, N'POLIZADETALLE_MSG_SUSPENDIDA', N'Póliza suspendida.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (622, 1, N'POLIZADETALLE_MSG_REACTIVADA', N'Póliza reactivada.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (623, 1, N'POLIZADETALLE_MSG_CANCELADA', N'Póliza cancelada.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (624, 1, N'POLIZADETALLE_MSG_RENOVADA', N'Póliza renovada por {0} meses.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (625, 1, N'POLIZADETALLE_MSG_COB_CAMBIADA', N'Cobertura cambiada y prima recalculada.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (626, 1, N'POLIZADETALLE_MSG_VEH_AGREGADO', N'Vehículo agregado a la póliza.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (627, 1, N'POLIZADETALLE_MOTIVO_BAJA_VEH', N'Baja por endoso', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (628, 1, N'POLIZADETALLE_MSG_SIN_PERMISO', N'No tiene permiso para realizar endosos.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (629, 1, N'COTIZAR_LBL_DATOS', N'Datos', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (630, 1, N'COTIZAR_LBL_SELECCIONE', N'-- Seleccione --', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (631, 1, N'COTIZAR_VAL_CLIENTE', N'Seleccione un cliente', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (632, 1, N'COTIZAR_VAL_PRODUCTO', N'Seleccione un producto', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (633, 1, N'COTIZAR_LBL_COBERTURA', N'Tipo de cobertura', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (634, 1, N'COTIZAR_VAL_COBERTURA', N'Seleccione una cobertura', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (635, 1, N'COTIZAR_LBL_VIGENCIA', N'Vigencia (meses)', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (636, 1, N'COTIZAR_LBL_MESES', N'{0} meses', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (637, 1, N'COTIZAR_LBL_VEHICULOS', N'Vehículos a asegurar (flota)', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (638, 1, N'COTIZAR_LBL_SIN_VEHICULOS', N'Este cliente no tiene vehículos cargados.', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (639, 1, N'COTIZAR_BTN_CARGAR_VEHICULOS', N'Cargar vehículos', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (640, 1, N'COTIZAR_VAL_VEHICULOS', N'Seleccione al menos un vehículo', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (641, 1, N'COTIZAR_LBL_DESCUENTOS', N'Descuentos a aplicar (opcional)', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (642, 1, N'COTIZAR_LBL_ESCALONADO', N'escalonado {0}%/{1}%', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (643, 1, N'COTIZAR_BTN_CALCULAR', N'Calcular cotización', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (644, 1, N'COTIZAR_LBL_DETALLE_VEH', N'Detalle por vehículo', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (645, 1, N'COTIZAR_COL_F_ANTIG', N'F.Antig', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (646, 1, N'COTIZAR_COL_F_TIPO', N'F.Tipo', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (647, 1, N'COTIZAR_COL_F_ZONA', N'F.Zona', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (648, 1, N'COTIZAR_LBL_FACTOR_CLIENTE', N'Factor cliente', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (649, 1, N'COTIZAR_LBL_ANTECEDENTES', N'Antecedentes', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (650, 1, N'COTIZAR_LBL_HISTORIAL', N'Historial', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (651, 1, N'COTIZAR_LBL_TOTAL', N'Total', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (652, 1, N'COTIZAR_LBL_DESC_APLICADOS', N'Descuentos aplicados', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (653, 1, N'COTIZAR_COL_MONTO', N'Monto', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (654, 1, N'COTIZAR_DESC_VACIO', N'Sin descuentos aplicados.', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (655, 1, N'COTIZAR_LBL_PRIMA_BASE', N'Prima base', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (656, 1, N'COTIZAR_LBL_TOTAL_DESC', N'Total descuentos', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (657, 1, N'COTIZAR_LBL_PRIMA_FINAL', N'Prima final (anual)', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (658, 1, N'COTIZAR_LBL_TOTAL_PERIODO', N'Total por {0} meses de vigencia: {1}', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (659, 1, N'COTIZAR_BTN_EMITIR', N'Emitir póliza desde esta cotización', N'COTIZAR', DATEADD(MILLISECOND, -60850, @Ahora)),
        (660, 1, N'ERR_CLIENTE_DNI_DUPLICADO', N'DNI ya registrado', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (661, 1, N'ERR_CLIENTE_DNI_REQUERIDO', N'DNI requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (662, 1, N'ERR_CLIENTE_NOMBRE_REQUERIDO', N'Nombre requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (663, 1, N'ERR_CLIENTE_APELLIDO_REQUERIDO', N'Apellido requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (664, 1, N'ERR_CLIENTE_SINIESTROS', N'Cantidad de siniestros inválida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (665, 1, N'ERR_CLIENTE_XML_INVALIDO', N'El archivo no es un XML de clientes válido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (666, 1, N'ERR_CLIENTE_XML_VACIO', N'El archivo no contiene clientes', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (667, 1, N'ERR_CLIENTE_XML_NINGUNO', N'No se importo ningún cliente. {0}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (668, 1, N'ERR_CLIENTE_XML_FILA', N'Cliente {0}: {1}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (669, 1, N'ERR_CLIENTE_XML_DNI_REPETIDO', N'DNI {0} repetido en el archivo', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (670, 1, N'ERR_CLIENTE_XML_DNI_REGISTRADO', N'DNI {0} ya registrado en un cliente activo', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (671, 1, N'ERR_CLIENTE_XML_FALTA_CAMPO', N'falta el campo {0}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (672, 1, N'ERR_CLIENTE_XML_CAMPO_VACIO', N'{0} vacío', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (673, 1, N'ERR_CLIENTE_XML_BOOLEANO', N'{0} debe ser true o false', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (674, 1, N'ERR_CLIENTE_XML_DNI', N'Dni inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (675, 1, N'ERR_CLIENTE_XML_NOMBRE', N'Nombre inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (676, 1, N'ERR_CLIENTE_XML_APELLIDO', N'Apellido inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (677, 1, N'ERR_CLIENTE_XML_EMAIL', N'Email inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (678, 1, N'ERR_CLIENTE_XML_TELEFONO', N'Teléfono inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (679, 1, N'ERR_CLIENTE_XML_ZONA', N'zona {0} inexistente', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (680, 1, N'ERR_CLIENTE_XML_FECHA', N'FechaNacimiento debe tener formato {0}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (681, 1, N'ERR_CLIENTE_XML_EDAD', N'edad fuera de rango (18 a 120)', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (682, 1, N'ERR_CLIENTE_XML_SINIESTROS', N'CantidadSiniestros debe ser un entero entre 0 y 100', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (683, 1, N'ERR_CATALOGO_DUPLICADO', N'Ya existe un registro con ese nombre o código: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (684, 1, N'ERR_VEHICULO_TIPO_ASEGURADO', N'No se puede cambiar el tipo entre moto y auto: el vehículo está asegurado en la póliza {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (685, 1, N'ERR_VEHICULO_PATENTE_DUPLICADA', N'Patente ya registrada', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (686, 1, N'ERR_VEHICULO_PATENTE', N'Patente requerida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (687, 1, N'ERR_VEHICULO_MARCA', N'Marca requerida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (688, 1, N'ERR_VEHICULO_MODELO', N'Modelo requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (689, 1, N'ERR_VEHICULO_ANIO', N'Año de fabricación inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (690, 1, N'ERR_VEHICULO_CLIENTE', N'Cliente requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (691, 1, N'ERR_VEHICULO_VALOR', N'Valor de mercado requerido y mayor a 0', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (692, 1, N'ERR_VEHICULO_SIN_PATENTE', N'Vehículo sin patente', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (693, 1, N'ERR_VEHICULO_SIN_CLIENTE', N'Vehículo sin cliente', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (694, 1, N'ERR_VEHICULO_YA_ASEGURADO', N'El vehículo ya está asegurado en la póliza {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (695, 1, N'ERR_COBERTURA_NOMBRE', N'Nombre requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (696, 1, N'ERR_COBERTURA_PRIMA', N'Prima base inválida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (697, 1, N'ERR_COBERTURA_PORCENTAJE', N'Porcentaje de prima debe estar entre 0 y 200', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (698, 1, N'ERR_PRODUCTO_NOMBRE', N'Nombre requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (699, 1, N'ERR_PRODUCTO_TIPO', N'Tipo de seguro requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (700, 1, N'ERR_PRODUCTO_PRIMA', N'Prima base debe ser mayor a 0', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (701, 1, N'ERR_PRODUCTO_EDADES', N'Rangos de edad invalidos', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (702, 1, N'ERR_PRODUCTO_ANIO', N'Año mínimo del vehículo inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (703, 1, N'ERR_FACTOR_CLAVE', N'Clave requerida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (704, 1, N'ERR_FACTOR_MULTIPLICADOR', N'Multiplicador debe ser mayor a 0', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (705, 1, N'ERR_DESCUENTO_CODIGO', N'Código requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (706, 1, N'ERR_DESCUENTO_NOMBRE', N'Nombre requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (707, 1, N'ERR_DESCUENTO_VALOR', N'Valor inválido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (708, 1, N'ERR_DESCUENTO_PORCENTAJE', N'Porcentaje no puede superar 100%', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (709, 1, N'ERR_COTIZACION_SIN_VEHICULOS', N'Debe seleccionar al menos un vehículo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (710, 1, N'ERR_COTIZACION_MAX_VEHICULOS', N'Máximo 20 vehículos por cotización.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (711, 1, N'ERR_COTIZACION_VIGENCIA', N'Vigencia debe estar entre 1 y 24 meses.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (712, 1, N'ERR_COTIZACION_CLIENTE', N'Cliente no encontrado o inactivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (713, 1, N'ERR_COTIZACION_CLIENTE_NO_VALIDADO', N'Cliente no validado.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (714, 1, N'ERR_COTIZACION_PRODUCTO', N'Producto no encontrado o inactivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (715, 1, N'ERR_COTIZACION_EDAD', N'Edad del cliente ({0}) fuera del rango del producto [{1}-{2}].', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (716, 1, N'ERR_COTIZACION_COBERTURA', N'Tipo de cobertura no encontrado o inactivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (717, 1, N'ERR_COTIZACION_VEHICULO', N'Vehículo #{0} no encontrado o inactivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (718, 1, N'ERR_COTIZACION_VEHICULO_AJENO', N'Vehículo {0} no pertenece al cliente.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (719, 1, N'ERR_COTIZACION_VEHICULO_ANIO', N'Vehículo {0} ({1}) anterior al año mínimo del producto ({2}).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (720, 1, N'ERR_COTIZACION_VEHICULO_ASEGURADO', N'El vehículo {0} ya está asegurado en la póliza {1}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (721, 1, N'ERR_POLIZA_COTIZACION_NO_EXISTE', N'Cotización no existe', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (722, 1, N'ERR_POLIZA_COTIZACION_INACTIVA', N'La cotización no está activa.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (723, 1, N'ERR_POLIZA_COTIZACION_VENCIDA', N'Cotización vencida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (724, 1, N'ERR_POLIZA_NO_EXISTE', N'Póliza no existe', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (725, 1, N'ERR_ENDOSO_INVOKER', N'Invoker requerido para deshacer.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (726, 1, N'ERR_ENDOSO_ACTIVAR_CANCELADA', N'No se puede activar una póliza cancelada o anulada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (727, 1, N'ERR_ENDOSO_POLIZA_CANCELADA', N'No se puede modificar una póliza cancelada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (728, 1, N'ERR_ENDOSO_POLIZA_CANCELADA_ANULADA', N'No se puede modificar una póliza cancelada o anulada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (729, 1, N'ERR_ENDOSO_VEHICULO', N'Vehículo no encontrado o inactivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (730, 1, N'ERR_ENDOSO_VEHICULO_AJENO', N'El vehículo no pertenece al cliente de la póliza.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (731, 1, N'ERR_ENDOSO_VEHICULO_EN_FLOTA', N'El vehículo ya está en la flota de la póliza.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (732, 1, N'ERR_ENDOSO_VEHICULO_NO_EN_POLIZA', N'El vehículo no está en esta póliza.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (733, 1, N'ERR_ENDOSO_VEHICULO_YA_BAJA', N'El vehículo ya está dado de baja.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (734, 1, N'ERR_ENDOSO_UNICO_VEHICULO', N'No se puede dar de baja el único vehículo activo de la póliza. Si corresponde, cancelá la póliza.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (735, 1, N'ERR_ENDOSO_COBERTURA_INVALIDA', N'Cobertura inválida.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (736, 1, N'ERR_ENDOSO_MISMA_COBERTURA', N'La nueva cobertura es la misma que la actual.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (737, 1, N'ERR_ENDOSO_COBERTURA_NO_ENCONTRADA', N'Cobertura no encontrada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (738, 1, N'ERR_ENDOSO_CANCELAR_MOTIVO', N'La cancelación requiere un motivo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (739, 1, N'ERR_ENDOSO_YA_CANCELADA', N'La póliza ya está cancelada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (740, 1, N'ERR_ENDOSO_RENOVAR_MESES', N'Meses de renovación fuera de rango (1-24).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (741, 1, N'ERR_ENDOSO_RENOVAR_TOPE', N'La póliza no puede quedar con más de {0} meses de cobertura por delante (hoy vence el {1}).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (742, 1, N'ERR_ENDOSO_ACTIVAR_NO_SUSPENDIDA', N'Solo se puede reactivar una póliza suspendida.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (743, 1, N'ERR_ENDOSO_POLIZA_SUSPENDIDA', N'La póliza está suspendida: reactivala antes de hacer este endoso.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (744, 1, N'ERR_ENDOSO_POLIZA_VENCIDA', N'La póliza venció el {0}: solo se puede renovar o cancelar.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (745, 1, N'ERR_COTIZACION_REQUIERE_APROBACION', N'Este cliente requiere aprobación especial: la cotización la tiene que hacer un supervisor.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (746, 1, N'ERR_COTIZACION_DESCUENTO_APROBACION', N'El descuento "{0}" requiere aprobación: solo lo puede aplicar un supervisor.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (747, 1, N'ERR_COTIZACION_PRODUCTO_SOLO_MOTO', N'El vehículo {0} no es una moto y el producto {1} solo cubre motos.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (748, 1, N'ERR_COTIZACION_PRODUCTO_SIN_MOTO', N'El vehículo {0} es una moto y el producto {1} no cubre motos.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (749, 1, N'ERR_CLIENTE_BAJA_CON_POLIZA', N'No se puede dar de baja: el cliente tiene la póliza {0} en curso. Cancelala primero.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (750, 1, N'ERR_POLIZA_MODIFICADA', N'La póliza cambió desde que abriste la pantalla: la modificó otro usuario o el pedido se envió dos veces. La operación no se aplicó; revisá los datos actuales.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (751, 1, N'ERR_REGISTRO_MODIFICADO', N'Otro usuario modificó este registro mientras lo editabas. Cerrá el formulario, volvé a abrirlo y repetí los cambios.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (752, 1, N'ERR_CLIENTE_INACTIVO', N'El cliente está dado de baja. Recargá la lista.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (753, 1, N'ERR_CLIENTE_RIESGO_SIN_PERMISO', N'Solo un supervisor o administrador puede quitar la aprobación especial o los antecedentes negativos, o bajar los siniestros de un cliente.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (754, 1, N'ERR_PRODUCTO_BAJA_CON_POLIZA', N'No se puede dar de baja: la póliza {0} en curso usa este producto.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (755, 1, N'ERR_COBERTURA_BAJA_CON_POLIZA', N'No se puede dar de baja: la póliza {0} en curso usa esta cobertura.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (756, 1, N'ERR_VEHICULO_BAJA_ASEGURADO', N'No se puede dar de baja: el vehículo {0} está asegurado en la póliza {1}. Sacalo de la póliza o cancelala primero.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (757, 1, N'ERR_VEHICULO_PATENTE_FORMATO', N'Patente inválida. Formatos: AB123CD o ABC123 (autos), A123BCD o 123ABC (motos).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (758, 1, N'ERR_USUARIO_CONTRASENA_ACTUAL', N'La contraseña actual no es correcta.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (759, 1, N'ERR_USUARIO_CONTRASENA_IGUAL', N'La contraseña nueva tiene que ser distinta de la actual.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (760, 1, N'ERR_BACKUP_RUTA_LARGA', N'La ruta es demasiado larga (máximo 259 caracteres con el nombre del archivo).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (761, 1, N'ERR_BACKUP_FALLO', N'No se pudo hacer el backup: {0}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (762, 1, N'ERR_BACKUP_CARPETA', N'la carpeta no existe o la cuenta de SQL Server no puede escribir en ella.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (763, 1, N'ERR_BACKUP_MOTOR', N'el motor de base de datos devolvió el error {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (764, 1, N'ERR_ENDOSO_RENOVAR_CANCELADA', N'No se puede renovar una póliza cancelada.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (765, 1, N'ERR_ENDOSO_SUSPENDER_NO_VIGENTE', N'Solo se puede suspender una póliza vigente.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (766, 1, N'ERR_BACKUP_DIRECTORIO', N'Directorio destino requerido.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (767, 1, N'ERR_BITACORA_DIAS', N'La cantidad de días tiene que estar entre 1 y {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (768, 1, N'ERR_BACKUP_SOLO_LOCAL', N'El backup solo se puede guardar en una carpeta local del servidor.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (769, 1, N'ERR_BACKUP_INTERVALO', N'El intervalo tiene que estar entre 0 y {0} minutos.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (770, 1, N'ERR_DESCUENTO_ESCALONADO_EXTRA', N'El descuento escalonado requiere un valor extra mayor a 0.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (771, 1, N'ERR_DESCUENTO_ESCALONADO_MINIMO', N'El descuento escalonado requiere un monto mínimo mayor a 0.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (772, 1, N'ERR_DESCUENTO_ESCALONADO_TOPE', N'El porcentaje base más el extra no puede superar el 100%.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (773, 1, N'ERR_LOGIN_FALLIDO', N'Usuario o contraseña incorrectos. Después de {0} intentos fallidos la cuenta se bloquea: si no podés ingresar, pedile ayuda a un administrador.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (774, 1, N'ERR_SOLO_WEBMASTER', N'Solo un webmaster puede realizar esta operación.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (775, 1, N'ERR_BACKUP_INTERVALO_GUARDAR', N'No se pudo guardar el intervalo del backup. Intentá de nuevo o avisale al administrador de la base.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (776, 1, N'BACKUP_MSG_AUTO_EN_CURSO', N'No se hizo backup al iniciar sesión: otro backup automático está en curso.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (777, 1, N'MANTENIMIENTO_LBL_RECALCULAR_BLOQUEADO', N'Las diferencias afectan a usuarios o permisos: no se pueden aceptar como correctas. Restaurá un backup.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (778, 1, N'MANTENIMIENTO_MSG_RECALCULO_ERROR', N'No se recalculó: no se pudieron leer algunas tablas. Probá de nuevo en unos minutos.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (779, 1, N'MANTENIMIENTO_MSG_RECALCULO_SEGURIDAD', N'No se recalculó: hay diferencias en usuarios o permisos. Restaurá un backup.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (780, 1, N'POLIZADETALLE_BTN_DESHACER', N'Deshacer último endoso', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (781, 1, N'POLIZADETALLE_CONFIRMAR_DESHACER', N'¿Deshacer el último endoso de esta póliza? Queda registrado como una nueva versión.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (782, 1, N'POLIZADETALLE_MSG_ENDOSO_DESHECHO', N'Se deshizo el endoso: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (783, 1, N'POLIZADETALLE_LBL_REVERTIDO_EL', N'Revertido {0}', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (784, 1, N'ERR_ENDOSO_NADA_PARA_DESHACER', N'No hay endosos para deshacer en esta sesión.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (785, 1, N'ERR_ENDOSO_DESHACER_NO_ULTIMO', N'Solo se puede deshacer el último endoso vigente de la póliza: ya fue revertido o hubo otro endoso después.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (786, 1, N'ERR_ENDOSO_DESHACER_CLIENTE_INACTIVO', N'No se puede deshacer la cancelación: el cliente de la póliza está dado de baja.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (787, 1, N'ERR_DESCUENTO_VIGENCIA', N'La fecha de inicio de vigencia no puede ser posterior a la de fin.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (788, 1, N'ERR_CLIENTE_FECHA_NAC_REQUERIDA', N'Fecha de nacimiento requerida', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (789, 1, N'ERR_CLIENTE_ZONA_REQUERIDA', N'Seleccione una zona', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (790, 1, N'ERR_FACTOR_CLAVE_RANGO', N'Clave "{0}" inválida: usá un rango como "18-25", un mínimo como "66+" o un valor como "3".', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (791, 1, N'ERR_FACTOR_RANGO_SUPERPUESTO', N'El rango "{0}" se superpone con el rango existente "{1}".', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (792, 1, N'ERR_FACTOR_CLAVE_ANTECEDENTES', N'Clave "{0}" inválida: usá una cantidad de siniestros de 0 a {1} o "{2}+".', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (793, 1, N'ERR_FACTOR_CLAVE_HISTORIAL', N'Clave "{0}" inválida: el historial solo admite "LIMPIO" o "CON_OBS".', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (794, 1, N'ERR_RESTORE_RUTA', N'Ruta de backup requerida.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (795, 1, N'ERR_RESTORE_BACKUP_DESCONOCIDO', N'El archivo no corresponde a un backup Full conocido de esta base.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (796, 1, N'ERR_LOGIN_REQUERIDOS', N'Usuario y contraseña requeridos', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (797, 1, N'ERR_TEXTO_NOMBRE', N'{0} no es válido: entre {1} y {2} caracteres, con letras y sin símbolos especiales.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (798, 1, N'ERR_TEXTO_LIBRE', N'{0} no es válido: hasta {1} caracteres y sin caracteres especiales.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (799, 1, N'CAMPO_NOMBRE', N'El nombre', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (800, 1, N'CAMPO_DESCRIPCION', N'La descripción', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (801, 1, N'CAMPO_MOTIVO', N'El motivo', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (802, 1, N'CAMPO_MARCA', N'La marca', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (803, 1, N'CAMPO_MODELO', N'El modelo', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (804, 1, N'CAMPO_TEXTO', N'El texto', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (805, 1, N'ERR_DATOS_PANTALLA', N'Los datos de la pantalla no son válidos. Recargá la página.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (806, 1, N'ERR_FACTOR_TIPO', N'Tipo de factor inválido.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (807, 1, N'ERR_FACTOR_CLAVE_FORMATO', N'La clave solo admite letras, números y guion bajo (de 2 a 50).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (808, 1, N'ERR_TRADUCCION_MARCADORES', N'El texto usa marcadores de posición que esta clave no admite.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (809, 1, N'ERR_CLIENTE_DIRECCION', N'dirección inválida (hasta 200 caracteres, con letras o números)', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (810, 1, N'ERR_USUARIO_FORMATO', N'El usuario debe tener de 3 a 50 letras, números, punto, guion o guion bajo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (811, 1, N'ERR_USUARIO_EMAIL', N'Email inválido (hasta 150 caracteres).', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (812, 1, N'ERR_USUARIO_CONTRASENA_MAX', N'La contraseña puede tener hasta 128 caracteres y no admite caracteres de control ni emojis.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (813, 1, N'ERR_BACKUP_RUTA_RELATIVA', N'La carpeta no puede contener "..".', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (814, 1, N'ERROR_MSG_DATOS_GRANDES', N'Los datos enviados son demasiado grandes: el máximo es 4 MB.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (815, 1, N'ERR_DESCUENTO_CODIGO_FORMATO', N'Código inválido: de 3 a 20 letras, números o guion bajo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (816, 1, N'ERR_DESCUENTO_FECHA_RANGO', N'Las fechas de vigencia tienen que ser de 1900 en adelante.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (817, 1, N'ERR_TRADUCCION_MODULO_FORMATO', N'El módulo solo admite letras, números y guion bajo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (818, 1, N'ERR_SIN_PERMISO', N'No tiene permiso para realizar esta operación.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (819, 1, N'ERR_VEHICULO_INACTIVO', N'El vehículo está dado de baja. Recargá la lista.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (820, 1, N'ERR_ENDOSO_MAX_VEHICULOS', N'La póliza ya tiene {0} vehículos, el máximo permitido.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (821, 1, N'ERR_CLIENTE_XML_MAXIMO', N'El archivo tiene {0} clientes; el máximo por importación es {1}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (822, 1, N'ERR_LOGIN_NO_DISPONIBLE', N'El sistema no está disponible en este momento. Intentá más tarde.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (823, 1, N'ERR_USUARIO_REQUERIDO', N'Usuario requerido', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (824, 1, N'ERR_USUARIO_EXISTE', N'Usuario ya existe', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (825, 1, N'ERR_USUARIO_NO_EXISTE', N'Usuario no existe', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (826, 1, N'ERR_USUARIO_BAJA_PROPIA', N'No podés darte de baja a vos mismo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (827, 1, N'ERR_USUARIO_SIN_COMPONENTES', N'Asignale al menos una familia o patente.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (828, 1, N'ERR_USUARIO_ULTIMO_WEBMASTER', N'Es el único webmaster: asignale la familia Webmaster a otro usuario antes.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (829, 1, N'ERR_USUARIO_ULTIMO_ADMIN', N'Es el único usuario que puede administrar usuarios: asignale la patente a otro antes.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (830, 1, N'ERR_USUARIO_SOLO_WEBMASTER_MODIFICA', N'Solo un webmaster puede modificar a otro webmaster.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (831, 1, N'ERR_USUARIO_SOLO_WEBMASTER_ASIGNA', N'Solo un webmaster puede asignar la familia o la patente Webmaster.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (832, 1, N'ERR_USUARIO_CONTRASENA_LARGO', N'La contraseña debe tener al menos 8 caracteres.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (833, 1, N'ERR_USUARIO_CONTRASENA_POLITICA', N'La contraseña debe incluir mayúscula, minúscula, número y carácter especial.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (834, 1, N'ERR_PATENTE_NO_EXISTE', N'La patente no existe.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (835, 1, N'ERR_PATENTE_NOMBRE_REQUERIDO', N'El nombre es requerido.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (836, 1, N'ERR_PATENTE_NOMBRE_LARGO', N'El nombre debe tener entre 3 y 100 caracteres.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (837, 1, N'ERR_FAMILIA_NOMBRE_EXISTE', N'Ya existe una familia llamada {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (838, 1, N'ERR_FAMILIA_NOMBRE_OTRA', N'Ya existe otra familia llamada {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (839, 1, N'ERR_FAMILIA_NO_EXISTE', N'La familia no existe.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (840, 1, N'ERR_FAMILIA_SOLO_WEBMASTER', N'Solo un webmaster puede modificar familias que incluyen la patente Webmaster.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (841, 1, N'ERR_FAMILIA_SISTEMA', N'Las familias del sistema no se pueden renombrar ni quitarles componentes.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (842, 1, N'ERR_FAMILIA_SE_CONTIENE', N'Una familia no puede contenerse a sí misma.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (843, 1, N'ERR_FAMILIA_CICLO', N'No se puede agregar {0} a {1}: {0} ya contiene a {1}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (844, 1, N'ERR_COMPONENTE_NO_DISPONIBLE', N'Alguno de los componentes seleccionados ya no está disponible.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (845, 1, N'ERR_COMPONENTE_NO_EXISTE', N'El componente no existe.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (846, 1, N'ERR_COMPONENTE_SISTEMA_BAJA', N'Los componentes del sistema no se pueden dar de baja.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (847, 1, N'ERR_COMPONENTE_EN_FAMILIAS', N'Antes de dar de baja hay que quitarlo de estas familias: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (848, 1, N'ERR_COMPONENTE_EN_USUARIOS', N'Lo tienen asignado estos usuarios: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (849, 1, N'ERR_COMPONENTE_DADO_DE_BAJA', N'{0} está dado de baja y no se puede asignar.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (850, 1, N'ERR_IDIOMA_CODIGO_EXISTE', N'Ya existe un idioma con el código {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (851, 1, N'ERR_IDIOMA_CODIGO_OTRO', N'Ya existe otro idioma con el código {0}.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (852, 1, N'ERR_IDIOMA_NO_EXISTE', N'El idioma no existe.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (853, 1, N'ERR_IDIOMA_QUITAR_DEFECTO', N'Para quitar el idioma por defecto, marcá otro como idioma por defecto.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (854, 1, N'ERR_IDIOMA_DEFECTO_DESACTIVAR', N'El idioma por defecto no se puede desactivar.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (855, 1, N'ERR_IDIOMA_DEFECTO_BAJA', N'El idioma por defecto no se puede dar de baja.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (856, 1, N'ERR_IDIOMA_INACTIVO_DEFECTO', N'Un idioma inactivo no puede ser el defecto.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (857, 1, N'ERR_IDIOMA_CODIGO_FORMATO', N'El código debe tener entre 2 y 5 letras (se admite guion), por ejemplo es, en o pt-br.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (858, 1, N'ERR_IDIOMA_NOMBRE_LARGO', N'El nombre debe tener entre 2 y 50 caracteres.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (859, 1, N'ERR_TRADUCCION_NO_EXISTE', N'La traducción no existe.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (860, 1, N'ERR_TRADUCCION_CLAVE_EXISTE', N'Ya existe la clave {0} en este idioma.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (861, 1, N'ERR_TRADUCCION_CLAVE_FORMATO', N'La clave debe tener entre 2 y 100 caracteres: letras, números, guion o guion bajo.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (862, 1, N'ERR_TRADUCCION_TEXTO_LARGO', N'El texto debe tener entre 1 y 500 caracteres.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (863, 1, N'ERR_TRADUCCION_TEXTO_MENOR', N'El texto no puede contener el carácter <.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (864, 1, N'ERR_TRADUCCION_MODULO_LARGO', N'El módulo no puede superar los 50 caracteres.', N'ERRORES', DATEADD(MILLISECOND, -60850, @Ahora)),
        (865, 1, N'ENDOSO_MOTIVO_EMISION', N'Emisión', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (866, 1, N'ENDOSO_MOTIVO_REVERSION', N'Reversión de {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (867, 1, N'ENDOSO_MOTIVO_REVERSION_ALTA', N'Reversión de endoso de alta', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (868, 1, N'ENDOSO_DESC_ACTIVAR', N'Activar póliza', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (869, 1, N'ENDOSO_DESC_SUSPENDER', N'Suspender póliza', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (870, 1, N'ENDOSO_DESC_SUSPENDER_MOTIVO', N'Suspender póliza: {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (871, 1, N'ENDOSO_DESC_CANCELAR', N'Cancelar póliza', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (872, 1, N'ENDOSO_DESC_CANCELAR_MOTIVO', N'Cancelar póliza: {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (873, 1, N'ENDOSO_DESC_RENOVAR', N'Renovar póliza por {0} meses', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (874, 1, N'ENDOSO_DESC_CAMBIAR_COBERTURA', N'Cambiar cobertura a #{0}', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (875, 1, N'ENDOSO_DESC_ALTA_VEHICULO', N'Alta de vehículo #{0} en flota', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (876, 1, N'ENDOSO_DESC_BAJA_VEHICULO', N'Baja de vehículo #{0} en flota', N'ENDOSOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (877, 1, N'ESTADOPOLIZA_VIGENTE', N'Vigente', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (878, 1, N'ESTADOPOLIZA_ANULADA', N'Anulada', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (879, 1, N'ESTADOPOLIZA_VENCIDA', N'Vencida', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (880, 1, N'ESTADOPOLIZA_SUSPENDIDA', N'Suspendida', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (881, 1, N'ESTADOPOLIZA_CANCELADA', N'Cancelada', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (882, 1, N'ESTADOPOLIZA_RENOVADA', N'Renovada', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (883, 1, N'TIPOENDOSO_ACTIVAR', N'Activación', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (884, 1, N'TIPOENDOSO_SUSPENDER', N'Suspensión', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (885, 1, N'TIPOENDOSO_CANCELAR', N'Cancelación', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (886, 1, N'TIPOENDOSO_RENOVAR', N'Renovación', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (887, 1, N'TIPOENDOSO_CAMBIARCOBERTURA', N'Cambio de cobertura', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (888, 1, N'TIPOENDOSO_ALTAVEHICULO', N'Alta de vehículo', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (889, 1, N'TIPOENDOSO_BAJAVEHICULO', N'Baja de vehículo', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (890, 1, N'TIPOEVENTOBITACORA_LOGINOK', N'Inicio de sesión', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (891, 1, N'TIPOEVENTOBITACORA_LOGINFAIL', N'Inicio de sesión fallido', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (892, 1, N'TIPOEVENTOBITACORA_LOGOUT', N'Cierre de sesión', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (893, 1, N'TIPOEVENTOBITACORA_ALTA', N'Alta', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (894, 1, N'TIPOEVENTOBITACORA_MODIFICACION', N'Modificación', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (895, 1, N'TIPOEVENTOBITACORA_BAJA', N'Baja', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (896, 1, N'TIPOEVENTOBITACORA_EMISION', N'Emisión', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (897, 1, N'TIPOEVENTOBITACORA_ENDOSO', N'Endoso', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (898, 1, N'TIPOEVENTOBITACORA_CAMBIOPERMISO', N'Cambio de permisos', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (899, 1, N'TIPOEVENTOBITACORA_SISTEMA', N'Sistema', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (900, 1, N'SEVERIDADBITACORA_INFO', N'Información', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (901, 1, N'SEVERIDADBITACORA_WARNING', N'Advertencia', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (902, 1, N'SEVERIDADBITACORA_ERROR', N'Error', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (903, 1, N'SEVERIDADBITACORA_CRITICAL', N'Crítico', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (904, 1, N'FORMAPAGO_CONTADO', N'Contado', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (905, 1, N'FORMAPAGO_MENSUAL', N'Mensual', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (906, 1, N'FORMAPAGO_TRIMESTRAL', N'Trimestral', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (907, 1, N'FORMAPAGO_SEMESTRAL', N'Semestral', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (908, 1, N'FORMAPAGO_ANUAL', N'Anual', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (909, 1, N'TIPOVEHICULO_SEDAN', N'Sedán', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (910, 1, N'TIPOVEHICULO_FAMILIAR', N'Familiar', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (911, 1, N'TIPOVEHICULO_SUV', N'SUV', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (912, 1, N'TIPOVEHICULO_CAMIONETA', N'Camioneta', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (913, 1, N'TIPOVEHICULO_COMERCIAL', N'Comercial', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (914, 1, N'TIPOVEHICULO_DEPORTIVO', N'Deportivo', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (915, 1, N'TIPOVEHICULO_COUPE', N'Coupé', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (916, 1, N'TIPOVEHICULO_PREMIUM', N'Premium', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (917, 1, N'TIPOVEHICULO_LUJO', N'Lujo', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (918, 1, N'TIPOVEHICULO_MOTO', N'Moto', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (919, 1, N'TIPOSEGURO_AUTO_PARTICULAR', N'Auto particular', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (920, 1, N'TIPOSEGURO_AUTO_COMERCIAL', N'Auto comercial', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (921, 1, N'TIPOSEGURO_MOTO', N'Moto', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (922, 1, N'BACKUP_TIPO_D', N'Full', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (923, 1, N'BACKUP_TIPO_I', N'Diferencial', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (924, 1, N'BACKUP_TIPO_L', N'Log', N'CATALOGOS', DATEADD(MILLISECOND, -60850, @Ahora)),
        (925, 1, N'PDF_TITULO_DOC', N'Póliza {0}', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (926, 1, N'PDF_TITULO', N'PÓLIZA DE SEGURO', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (927, 1, N'PDF_ENCABEZADO', N'InsurMaster — Sistema de gestión digital de productos de seguros', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (928, 1, N'PDF_LBL_NUMERO', N'Número de póliza:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (929, 1, N'PDF_LBL_ESTADO', N'Estado:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (930, 1, N'PDF_LBL_FECHA_EMISION', N'Fecha emisión:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (931, 1, N'PDF_LBL_VIGENCIA', N'Vigencia:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (932, 1, N'PDF_LBL_FORMA_PAGO', N'Forma de pago:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (933, 1, N'PDF_SEC_ASEGURADO', N'ASEGURADO', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (934, 1, N'PDF_LBL_NOMBRE', N'Nombre:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (935, 1, N'PDF_LBL_DNI', N'DNI:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (936, 1, N'PDF_LBL_EMAIL', N'Email:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (937, 1, N'PDF_LBL_TELEFONO', N'Teléfono:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (938, 1, N'PDF_LBL_DIRECCION', N'Dirección:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (939, 1, N'PDF_SEC_PRODUCTO', N'PRODUCTO Y COBERTURA', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (940, 1, N'PDF_LBL_PRODUCTO', N'Producto:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (941, 1, N'PDF_LBL_TIPO', N'Tipo:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (942, 1, N'PDF_LBL_COBERTURA', N'Cobertura:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (943, 1, N'PDF_LBL_CATEGORIA', N'Categoría:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (944, 1, N'PDF_LBL_SUMA', N'Suma asegurada:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (945, 1, N'PDF_LBL_FRANQUICIA', N'Franquicia:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (946, 1, N'PDF_SEC_VEHICULOS_FLOTA', N'VEHÍCULOS ASEGURADOS (FLOTA)', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (947, 1, N'PDF_SEC_VEHICULO', N'VEHÍCULO ASEGURADO', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (948, 1, N'PDF_COL_PATENTE', N'Patente', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (949, 1, N'PDF_COL_MARCA_MODELO', N'Marca / Modelo', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (950, 1, N'PDF_COL_ANIO', N'Año', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (951, 1, N'PDF_COL_TIPO', N'Tipo', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (952, 1, N'PDF_COL_PRIMA', N'Prima', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (953, 1, N'PDF_LBL_BAJA', N'(BAJA)', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (954, 1, N'PDF_SEC_TOTAL', N'TOTAL', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (955, 1, N'PDF_LBL_PRIMA_TOTAL', N'Prima total:', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (956, 1, N'PDF_PIE', N'Documento generado el {0} - Póliza {1}', N'PDF', DATEADD(MILLISECOND, -60850, @Ahora)),
        (957, 1, N'INTEGRIDAD_TODA_LA_TABLA', N'{0} (toda la tabla)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (958, 1, N'INTEGRIDAD_DVH_FALTANTE', N'Falta el dígito verificador de la fila (posible manipulación)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (959, 1, N'INTEGRIDAD_DVH_DISTINTO', N'Fila modificada por fuera de la aplicación', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (960, 1, N'INTEGRIDAD_DVV_FALTANTE', N'Falta el control de verificación de la tabla (posible borrado)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (961, 1, N'INTEGRIDAD_DVV_DISTINTO', N'El control de verificación de la tabla no coincide', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (962, 1, N'INTEGRIDAD_INCONSISTENCIA', N'Inconsistencia de integridad', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (963, 1, N'INTEGRIDAD_NO_VERIFICADA', N'No se pudo verificar la tabla (error al leerla)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (964, 1, N'FAMILIA_OPERADOR', N'Operador', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (965, 1, N'FAMILIA_SUPERVISOR', N'Supervisor', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (966, 1, N'FAMILIA_ADMINISTRADOR', N'Administrador', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (967, 1, N'FAMILIA_WEBMASTER', N'Webmaster', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (968, 1, N'PATENTE_ABM_CLIENTE', N'Administración de clientes', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (969, 1, N'PATENTE_ABM_VEHICULO', N'Administración de vehículos', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (970, 1, N'PATENTE_COTIZAR', N'Realizar cotizaciones', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (971, 1, N'PATENTE_EMITIR_POLIZA', N'Emitir pólizas', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (972, 1, N'PATENTE_ENDOSAR_POLIZA', N'Realizar endosos', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (973, 1, N'PATENTE_ABM_COBERTURA', N'Administración de tipos de cobertura', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (974, 1, N'PATENTE_ABM_FACTOR', N'Administración de factores de riesgo', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (975, 1, N'PATENTE_ABM_PRODUCTO', N'Administración de productos', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (976, 1, N'PATENTE_ABM_DESCUENTO', N'Administración de descuentos', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (977, 1, N'PATENTE_ABM_USUARIO', N'Administración de usuarios', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (978, 1, N'PATENTE_ABM_FAMILIA', N'Administración de familias', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (979, 1, N'PATENTE_ABM_PATENTE', N'Administración de patentes', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (980, 1, N'PATENTE_ABM_IDIOMA', N'Administración de idiomas', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (981, 1, N'PATENTE_VER_BITACORA', N'Ver bitácora del sistema', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (982, 1, N'PATENTE_WEBMASTER', N'Acceso de emergencia con bypass de DV', N'SEGURIDAD', DATEADD(MILLISECOND, -60850, @Ahora)),
        (983, 1, N'BITACORA_MOD_AUTH', N'Autenticación', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (984, 1, N'BITACORA_MOD_BACKUP', N'Backup', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (985, 1, N'BITACORA_MOD_BITACORA', N'Bitácora', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (986, 1, N'BITACORA_MOD_CLIENTE', N'Cliente', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (987, 1, N'BITACORA_MOD_COTIZACION', N'Cotización', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (988, 1, N'BITACORA_MOD_DESCUENTO', N'Descuento', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (989, 1, N'BITACORA_MOD_ERROR', N'Error', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (990, 1, N'BITACORA_MOD_FACTORRIESGO', N'Factor de riesgo', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (991, 1, N'BITACORA_MOD_FAMILIA', N'Familia', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (992, 1, N'BITACORA_MOD_IDIOMA', N'Idioma', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (993, 1, N'BITACORA_MOD_INTEGRIDAD', N'Integridad', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (994, 1, N'BITACORA_MOD_PATENTE', N'Patente', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (995, 1, N'BITACORA_MOD_POLIZA', N'Póliza', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (996, 1, N'BITACORA_MOD_PRODUCTO', N'Producto', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (997, 1, N'BITACORA_MOD_RESTORE', N'Restore', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (998, 1, N'BITACORA_MOD_TIPOCOBERTURA', N'Tipo de cobertura', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (999, 1, N'BITACORA_MOD_TRADUCCION', N'Traducción', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1000, 1, N'BITACORA_MOD_USUARIO', N'Usuario', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora));
    INSERT INTO Traduccion (Id, IdiomaId, Clave, Texto, Modulo, FechaCreacion) VALUES
        (1001, 1, N'BITACORA_MOD_VEHICULO', N'Vehículo', N'BITACORA', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1002, 1, N'DATOENDOSO_NUMEROPOLIZA', N'Número de póliza', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1003, 1, N'DATOENDOSO_PRIMA', N'Prima', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1004, 1, N'DATOENDOSO_ESTADO', N'Estado', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1005, 1, N'DATOENDOSO_VEHICULOID', N'Vehículo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1006, 1, N'DATOENDOSO_PRIMAAGREGADA', N'Prima agregada', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1007, 1, N'DATOENDOSO_PRIMATOTAL', N'Prima total', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1008, 1, N'DATOENDOSO_POLIZAVEHICULOID', N'Vehículo en póliza', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1009, 1, N'DATOENDOSO_PRIMAVEHICULO', N'Prima del vehículo', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1010, 1, N'DATOENDOSO_COBERTURAID', N'Cobertura', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1011, 1, N'DATOENDOSO_FECHAFIN', N'Fin de vigencia', N'POLIZADETALLE', DATEADD(MILLISECOND, -60850, @Ahora)),
        (1012, 2, N'BTN_EDITAR', N'Edit', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1013, 2, N'BTN_BAJA', N'Deactivate', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1014, 2, N'BTN_ELIMINAR', N'Delete', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1015, 2, N'BTN_GUARDAR_CAMBIOS', N'Save changes', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1016, 2, N'BTN_CANCELAR', N'Cancel', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1017, 2, N'BTN_BUSCAR', N'Search', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1018, 2, N'BTN_LIMPIAR', N'Clear', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1019, 2, N'BTN_VOLVER', N'Back', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1020, 2, N'BTN_CERRAR', N'Close', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1021, 2, N'BTN_ADMINISTRAR', N'Manage', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1022, 2, N'COL_NOMBRE', N'Name', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1023, 2, N'COL_CODIGO', N'Code', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1024, 2, N'COL_DESCRIPCION', N'Description', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1025, 2, N'COL_ESTADO', N'Status', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1026, 2, N'COL_FECHA', N'Date', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1027, 2, N'COL_ACCIONES', N'Actions', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1028, 2, N'LBL_SELECCIONAR', N'Select...', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1029, 2, N'LBL_TODOS', N'All', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1030, 2, N'LBL_SI', N'Yes', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1031, 2, N'LBL_NO', N'No', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1032, 2, N'LBL_ACTIVO', N'Active', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1033, 2, N'LBL_INACTIVO', N'Inactive', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1034, 2, N'CONFIRMAR_BAJA', N'Deactivate this record?', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1035, 2, N'CONFIRMAR_BAJA_DE', N'Deactivate {0}?', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1036, 2, N'LBL_RESULTADOS', N'{0} result(s)', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1037, 2, N'LBL_BUSCAR', N'Search', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1038, 2, N'LBL_FORMATO_FECHA', N'YYYY/MM/DD', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1039, 2, N'LBL_ABRIR_CALENDARIO', N'Open calendar', N'COMUN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1040, 2, N'MENU_DASHBOARD', N'Dashboard', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1041, 2, N'MENU_CLIENTES', N'Customers', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1042, 2, N'MENU_COTIZACIONES', N'Quotes', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1043, 2, N'MENU_POLIZAS', N'Policies', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1044, 2, N'MENU_CATALOGOS', N'Catalogs', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1045, 2, N'MENU_PRODUCTOS', N'Products', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1046, 2, N'MENU_COBERTURAS', N'Coverage types', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1047, 2, N'MENU_FACTORES', N'Risk factors', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1048, 2, N'MENU_DESCUENTOS', N'Discounts', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1049, 2, N'MENU_SEGURIDAD', N'Security', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1050, 2, N'MENU_USUARIOS', N'Users', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1051, 2, N'MENU_FAMILIAS', N'Families', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1052, 2, N'MENU_PATENTES', N'Permissions', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1053, 2, N'MENU_BITACORA', N'Audit log', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1054, 2, N'MENU_BACKUP', N'Backup', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1055, 2, N'MENU_IDIOMAS', N'Languages', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1056, 2, N'MENU_IDIOMA', N'Language', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1057, 2, N'MENU_USUARIO', N'User', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1058, 2, N'MENU_SALIR', N'Sign out', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1059, 2, N'MENU_CAMBIAR_CLAVE', N'Change password', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1060, 2, N'MENU_TOGGLE', N'Toggle navigation', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1061, 2, N'MENU_FOOTER', N'© 2026 InsurMaster. All rights reserved.', N'MENU', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1062, 2, N'LOGIN_TITULO', N'Sign in', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1063, 2, N'LOGIN_USUARIO', N'Username', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1064, 2, N'LOGIN_CONTRASENA', N'Password', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1065, 2, N'LOGIN_INGRESAR', N'Sign in', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1066, 2, N'LOGIN_SUBTITULO', N'Enter your username and password to continue.', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1067, 2, N'LOGIN_LEMA', N'Car insurance quoting and management, all in one place.', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1068, 2, N'LOGIN_MOSTRAR_CLAVE', N'Show password', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1069, 2, N'LOGIN_OCULTAR_CLAVE', N'Hide password', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1070, 2, N'LOGIN_VAL_USUARIO', N'Username is required', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1071, 2, N'LOGIN_VAL_USUARIO_FORMATO', N'Invalid username', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1072, 2, N'LOGIN_VAL_CONTRASENA', N'Password is required', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1073, 2, N'LOGIN_VAL_CONTRASENA_MIN', N'At least 6 characters', N'LOGIN', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1074, 2, N'PATENTES_TIT', N'Permissions', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1075, 2, N'PATENTES_COL_ORIGEN', N'Origin', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1076, 2, N'PATENTES_LBL_SISTEMA', N'System', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1077, 2, N'PATENTES_LBL_PROPIA', N'Custom', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1078, 2, N'PATENTES_VACIO', N'There are no permissions yet.', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1079, 2, N'PATENTES_TIT_EDITAR', N'Edit permission', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1080, 2, N'PATENTES_VAL_NOMBRE', N'Enter a name', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1081, 2, N'PATENTES_MSG_ACTUALIZADA', N'Permission updated.', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1082, 2, N'PATENTES_MSG_BAJA', N'Permission deactivated.', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1083, 2, N'PATENTES_PH_BUSCAR', N'Code or name', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1084, 2, N'PATENTES_PH_NOMBRE', N'Monthly report', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1085, 2, N'PATENTES_SUB_FIJAS', N'Permissions defined by the system, one per feature. They are handed out by building families in the Families screen.', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1086, 2, N'PATENTES_COL_ASIGNADA', N'Assigned to', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1087, 2, N'PATENTES_LBL_SIN_ASIGNAR', N'Not assigned', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1088, 2, N'PATENTES_LBL_FAMILIAS', N'Families: {0}', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1089, 2, N'PATENTES_LBL_USUARIOS', N'Users: {0}', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1090, 2, N'PATENTES_LBL_CODIGO_EN_CODIGO', N'The code cannot be changed: the system uses it to enable the feature.', N'PATENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1091, 2, N'IDIOMAS_TIT', N'Languages', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1092, 2, N'IDIOMAS_SUB', N'Available languages and the texts of every screen', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1093, 2, N'IDIOMAS_BTN_NUEVO', N'New language', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1094, 2, N'IDIOMAS_BTN_CREAR', N'Create language', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1095, 2, N'IDIOMAS_BTN_TRADUCCIONES', N'Translations', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1096, 2, N'IDIOMAS_BTN_DEFECTO', N'Set as default', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1097, 2, N'IDIOMAS_COL_TRADUCCIONES', N'Translations', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1098, 2, N'IDIOMAS_LBL_DEFECTO', N'Default', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1099, 2, N'IDIOMAS_LBL_PENDIENTES', N'{0} pending', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1100, 2, N'IDIOMAS_LBL_PENDIENTE', N'Pending', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1101, 2, N'IDIOMAS_VACIO', N'There are no languages yet.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1102, 2, N'IDIOMAS_TIT_NUEVO', N'New language', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1103, 2, N'IDIOMAS_TIT_EDITAR', N'Edit language: {0}', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1104, 2, N'IDIOMAS_CHK_DEFECTO', N'Default language', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1105, 2, N'IDIOMAS_AYUDA_COPIA', N'When a language is created, every text of the default language is copied and marked with * so you can complete it.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1106, 2, N'IDIOMAS_VAL_CODIGO', N'Enter a code', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1107, 2, N'IDIOMAS_VAL_CODIGO_FORMATO', N'Two letters, or two-two: for example en or pt-br', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1108, 2, N'IDIOMAS_VAL_NOMBRE', N'Enter a name', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1109, 2, N'IDIOMAS_MSG_CREADO', N'Language created. {0} translations were copied and marked with * to be completed.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1110, 2, N'IDIOMAS_MSG_GUARDADO', N'Language saved.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1111, 2, N'IDIOMAS_MSG_DEFECTO', N'The default language was updated.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1112, 2, N'IDIOMAS_MSG_BAJA', N'Language deactivated.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1113, 2, N'IDIOMAS_TIT_TRADUCCIONES', N'Translations', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1114, 2, N'IDIOMAS_TIT_TRADUCCIONES_DE', N'{0} translations', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1115, 2, N'IDIOMAS_BTN_NUEVA_TRAD', N'New translation', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1116, 2, N'IDIOMAS_BTN_CREAR_TRAD', N'Create translation', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1117, 2, N'IDIOMAS_LBL_MODULO', N'Module', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1118, 2, N'IDIOMAS_LBL_BUSCAR', N'Search', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1119, 2, N'IDIOMAS_PH_BUSCAR', N'Key or text', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1120, 2, N'IDIOMAS_COL_CLAVE', N'Key', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1121, 2, N'IDIOMAS_COL_TEXTO', N'Text', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1122, 2, N'IDIOMAS_TRAD_VACIO', N'There are no translations to show.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1123, 2, N'IDIOMAS_TIT_NUEVA_TRAD', N'New translation', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1124, 2, N'IDIOMAS_TIT_EDITAR_TRAD', N'Edit translation: {0}', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1125, 2, N'IDIOMAS_VAL_CLAVE', N'Enter a key', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1126, 2, N'IDIOMAS_VAL_CLAVE_FORMATO', N'Letters, digits, hyphen or underscore', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1127, 2, N'IDIOMAS_VAL_TEXTO', N'Enter the text', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1128, 2, N'IDIOMAS_MSG_TRAD_GUARDADA', N'Translation saved.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1129, 2, N'IDIOMAS_MSG_TRAD_ELIMINADA', N'Translation deleted.', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1130, 2, N'IDIOMAS_CONFIRMAR_ELIMINAR', N'Delete translation {0}?', N'IDIOMAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1131, 2, N'COBERTURAS_TIT', N'Coverage types', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1132, 2, N'COBERTURAS_SUB', N'Scopes a policy can have', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1133, 2, N'COBERTURAS_BTN_NUEVA', N'New coverage', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1134, 2, N'COBERTURAS_BTN_CREAR', N'Create coverage', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1135, 2, N'COBERTURAS_COL_CATEGORIA', N'Category', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1136, 2, N'COBERTURAS_COL_PCT_PRIMA', N'% Premium', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1137, 2, N'COBERTURAS_COL_SUMA_ASEG', N'Sum insured', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1138, 2, N'COBERTURAS_COL_FRANQ', N'Deductible', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1139, 2, N'COBERTURAS_VACIO', N'No coverages registered.', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1140, 2, N'COBERTURAS_TIT_NUEVA', N'New coverage', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1141, 2, N'COBERTURAS_TIT_EDITAR', N'Edit coverage #{0}', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1142, 2, N'COBERTURAS_LBL_PCT_PRIMA', N'Percentage of premium (%)', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1143, 2, N'COBERTURAS_LBL_FRANQUICIA', N'Deductible', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1144, 2, N'COBERTURAS_LBL_LIMITE', N'Coverage limit', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1145, 2, N'COBERTURAS_LBL_SUMA', N'Sum insured', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1146, 2, N'COBERTURAS_LBL_PRIMA_BASE', N'Base premium', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1147, 2, N'COBERTURAS_LBL_RC', N'Third-party liability', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1148, 2, N'COBERTURAS_LBL_TERCEROS', N'Comprehensive third-party', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1149, 2, N'COBERTURAS_LBL_TODO_RIESGO', N'All risks', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1150, 2, N'COBERTURAS_VAL_NOMBRE', N'Name is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1151, 2, N'COBERTURAS_VAL_CATEGORIA', N'Category is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1152, 2, N'COBERTURAS_VAL_PCT', N'Percentage is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1153, 2, N'COBERTURAS_VAL_NUMERO', N'Must be a valid number', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1154, 2, N'COBERTURAS_VAL_PCT_RANGO', N'Between 0 and 200', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1155, 2, N'COBERTURAS_VAL_RANGO', N'Out of range', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1156, 2, N'COBERTURAS_VAL_FRANQ_SUMA', N'Deductible exceeds the sum insured', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1157, 2, N'COBERTURAS_VAL_LIMITE_SUMA', N'Limit is below the sum insured', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1158, 2, N'COBERTURAS_VAL_SUMA', N'Sum insured is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1159, 2, N'COBERTURAS_VAL_SUMA_POSITIVA', N'Must be greater than 0', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1160, 2, N'COBERTURAS_VAL_PRIMA', N'Premium is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1161, 2, N'COBERTURAS_VAL_DESC', N'Description is required', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1162, 2, N'COBERTURAS_MSG_GUARDADA', N'Coverage saved.', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1163, 2, N'COBERTURAS_MSG_BAJA', N'Coverage deactivated.', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1164, 2, N'COBERTURAS_PH_BUSCAR', N'Name or description', N'COBERTURAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1165, 2, N'PRODUCTOS_TIT', N'Products', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1166, 2, N'PRODUCTOS_SUB', N'Insurance plans available for quoting', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1167, 2, N'PRODUCTOS_BTN_NUEVO', N'New product', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1168, 2, N'PRODUCTOS_BTN_CREAR', N'Create product', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1169, 2, N'PRODUCTOS_COL_TIPO', N'Type', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1170, 2, N'PRODUCTOS_COL_EDAD', N'Age', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1171, 2, N'PRODUCTOS_COL_ANIO_MIN', N'Min. vehicle year', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1172, 2, N'PRODUCTOS_VACIO', N'There are no products yet.', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1173, 2, N'PRODUCTOS_TIT_NUEVO', N'New product', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1174, 2, N'PRODUCTOS_TIT_EDITAR', N'Edit: {0}', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1175, 2, N'PRODUCTOS_LBL_TIPO_SEGURO', N'Insurance type', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1176, 2, N'PRODUCTOS_LBL_PRIMA_BASE', N'Base premium', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1177, 2, N'PRODUCTOS_LBL_EDAD_MIN', N'Minimum age', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1178, 2, N'PRODUCTOS_LBL_EDAD_MAX', N'Maximum age', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1179, 2, N'PRODUCTOS_LBL_ANIO_MIN', N'Minimum vehicle year', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1180, 2, N'PRODUCTOS_VAL_NOMBRE', N'Enter a name', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1181, 2, N'PRODUCTOS_VAL_TIPO', N'Choose a type', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1182, 2, N'PRODUCTOS_VAL_PRIMA', N'Enter the premium', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1183, 2, N'PRODUCTOS_VAL_PRIMA_FORMATO', N'Invalid premium', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1184, 2, N'PRODUCTOS_VAL_RANGO', N'Out of range', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1185, 2, N'PRODUCTOS_VAL_REQUERIDA', N'Required', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1186, 2, N'PRODUCTOS_VAL_REQUERIDO', N'Required', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1187, 2, N'PRODUCTOS_VAL_EDAD_MIN_RANGO', N'Between 16 and 100', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1188, 2, N'PRODUCTOS_VAL_EDAD_MIN_MAX', N'Cannot exceed the maximum', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1189, 2, N'PRODUCTOS_VAL_EDAD_MAX_RANGO', N'Between 16 and 120', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1190, 2, N'PRODUCTOS_VAL_ANIO_RANGO', N'Between 1900 and 2100', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1191, 2, N'PRODUCTOS_VAL_DESC', N'Enter a description', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1192, 2, N'PRODUCTOS_MSG_CREADO', N'Product created.', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1193, 2, N'PRODUCTOS_MSG_ACTUALIZADO', N'Product updated.', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1194, 2, N'PRODUCTOS_MSG_BAJA', N'Product deactivated.', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1195, 2, N'PRODUCTOS_PH_BUSCAR', N'Name or description', N'PRODUCTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1196, 2, N'FACTORES_TIT', N'Risk factors', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1197, 2, N'FACTORES_SUB', N'Multipliers that adjust the premium', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1198, 2, N'FACTORES_BTN_NUEVO', N'New factor', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1199, 2, N'FACTORES_BTN_CREAR', N'Create factor', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1200, 2, N'FACTORES_LBL_EDAD', N'Age', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1201, 2, N'FACTORES_LBL_ZONA', N'Zone', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1202, 2, N'FACTORES_LBL_ANTIGUEDAD', N'Vehicle age', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1203, 2, N'FACTORES_LBL_TIPO_VEHICULO', N'Vehicle type', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1204, 2, N'FACTORES_LBL_ANTECEDENTES', N'Claims history', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1205, 2, N'FACTORES_LBL_HISTORIAL', N'Record', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1206, 2, N'FACTORES_TIT_GRILLA', N'{0} factors', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1207, 2, N'FACTORES_LBL_TIPO', N'Type: {0}', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1208, 2, N'FACTORES_AYUDA_EDAD', N'Age range in years, e.g. "18-25", "26-35", "66+".', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1209, 2, N'FACTORES_AYUDA_ZONA', N'Zone code, e.g. CABA, GBA, INTERIOR, RURAL.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1210, 2, N'FACTORES_AYUDA_ANTIGUEDAD', N'Vehicle age range in years, e.g. "0-3", "4-7", "16+".', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1211, 2, N'FACTORES_AYUDA_TIPO_VEHICULO', N'Vehicle category in uppercase, e.g. SEDAN, SUV, MOTO.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1212, 2, N'FACTORES_AYUDA_ANTECEDENTES', N'Number of claims, e.g. "0", "1", "2", "4+".', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1213, 2, N'FACTORES_AYUDA_HISTORIAL', N'Record code: "LIMPIO" or "CON_OBS".', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1214, 2, N'FACTORES_COL_CLAVE', N'Key', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1215, 2, N'FACTORES_COL_MULT', N'Mult.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1216, 2, N'FACTORES_VACIO', N'No factors registered for this type.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1217, 2, N'FACTORES_TIT_NUEVO', N'New factor', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1218, 2, N'FACTORES_TIT_EDITAR', N'Edit: {0}', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1219, 2, N'FACTORES_LBL_MULTIPLICADOR', N'Multiplier', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1220, 2, N'FACTORES_VAL_CLAVE', N'Enter a key', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1221, 2, N'FACTORES_VAL_MULT', N'Enter a multiplier', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1222, 2, N'FACTORES_VAL_NUMERO', N'Must be a valid number', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1223, 2, N'FACTORES_VAL_RANGO', N'Out of range', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1224, 2, N'FACTORES_VAL_DECIMALES', N'Up to 4 decimal places', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1225, 2, N'FACTORES_VAL_DESC_LARGO', N'Up to 500 characters', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1226, 2, N'FACTORES_TIT_MAPA', N'Zone map', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1227, 2, N'FACTORES_LBL_LEYENDA', N'Legend', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1228, 2, N'FACTORES_LBL_SIN_FACTOR', N'(no factor)', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1229, 2, N'FACTORES_LBL_ZONAS_EN_MAPA', N'On the map', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1230, 2, N'FACTORES_LBL_MAPA_AMBA', N'Detail: CABA and GBA', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1231, 2, N'FACTORES_LBL_ZONAS_SIN_AREA', N'No area on the map', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1232, 2, N'FACTORES_AYUDA_ZONAS_SIN_AREA', N'Assigned by type of place (e.g. rural), not by location: they have no region of their own to draw.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1233, 2, N'FACTORES_LBL_MAPA_MULT', N'Multiplier:', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1234, 2, N'FACTORES_LBL_MAPA_CLIENTES', N'Customers in zone:', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1235, 2, N'FACTORES_MSG_CREADO', N'Factor created.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1236, 2, N'FACTORES_MSG_ACTUALIZADO', N'Factor updated.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1237, 2, N'FACTORES_MSG_BAJA', N'Factor deactivated.', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1238, 2, N'FACTORES_PH_BUSCAR', N'Key or description', N'FACTORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1239, 2, N'DESCUENTOS_TIT', N'Discounts', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1240, 2, N'DESCUENTOS_SUB', N'Promotions applicable to a quote', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1241, 2, N'DESCUENTOS_BTN_NUEVO', N'New discount', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1242, 2, N'DESCUENTOS_BTN_CREAR', N'Create discount', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1243, 2, N'DESCUENTOS_COL_TIPO', N'Type', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1244, 2, N'DESCUENTOS_COL_VALOR', N'Value', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1245, 2, N'DESCUENTOS_VACIO', N'No discounts registered.', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1246, 2, N'DESCUENTOS_TIT_NUEVO', N'New discount', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1247, 2, N'DESCUENTOS_TIT_EDITAR', N'Edit discount #{0}', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1248, 2, N'DESCUENTOS_LBL_PORCENTAJE', N'Percentage', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1249, 2, N'DESCUENTOS_LBL_MONTO_FIJO', N'Fixed amount', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1250, 2, N'DESCUENTOS_LBL_ESCALONADO', N'Tiered', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1251, 2, N'DESCUENTOS_LBL_VALOR', N'Value (% or $)', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1252, 2, N'DESCUENTOS_LBL_VALOR_EXTRA', N'Extra value (tiered)', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1253, 2, N'DESCUENTOS_LBL_MONTO_MIN', N'Minimum amount (tiered)', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1254, 2, N'DESCUENTOS_LBL_VIGENCIA_DESDE', N'Valid from', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1255, 2, N'DESCUENTOS_LBL_VIGENCIA_HASTA', N'Valid until', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1256, 2, N'DESCUENTOS_LBL_REQUIERE_APROB', N'Requires approval', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1257, 2, N'DESCUENTOS_VAL_CODIGO', N'Code is required', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1258, 2, N'DESCUENTOS_VAL_CODIGO_FORMATO', N'Invalid code: 3 to 20 letters, numbers or underscores', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1259, 2, N'DESCUENTOS_VAL_NOMBRE', N'Name is required', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1260, 2, N'DESCUENTOS_VAL_TIPO', N'Type is required', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1261, 2, N'DESCUENTOS_VAL_VALOR', N'Value is required', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1262, 2, N'DESCUENTOS_VAL_NUMERO', N'Must be a valid number', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1263, 2, N'DESCUENTOS_VAL_VALOR_RANGO', N'Value out of range', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1264, 2, N'DESCUENTOS_VAL_VALOR_EXTRA_RANGO', N'Extra value out of range', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1265, 2, N'DESCUENTOS_VAL_MONTO_MIN_RANGO', N'Minimum amount out of range', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1266, 2, N'DESCUENTOS_VAL_VIGENCIA', N'Invalid validity period', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1267, 2, N'DESCUENTOS_VAL_DESC_LARGO', N'Up to 500 characters', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1268, 2, N'DESCUENTOS_MSG_GUARDADO', N'Discount saved.', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1269, 2, N'DESCUENTOS_MSG_BAJA', N'Discount deactivated.', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1270, 2, N'DESCUENTOS_PH_BUSCAR', N'Code, name or description', N'DESCUENTOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1271, 2, N'USUARIOS_TIT', N'Users', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1272, 2, N'CAMBIARCLAVE_TIT', N'Change password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1273, 2, N'CAMBIARCLAVE_SUB', N'Change the password you use to sign in.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1274, 2, N'CAMBIARCLAVE_LBL_ACTUAL', N'Current password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1275, 2, N'CAMBIARCLAVE_LBL_NUEVA', N'New password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1276, 2, N'CAMBIARCLAVE_LBL_REPETIR', N'Repeat new password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1277, 2, N'CAMBIARCLAVE_VAL_ACTUAL', N'Enter your current password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1278, 2, N'CAMBIARCLAVE_VAL_REPETIR', N'Repeat the new password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1279, 2, N'CAMBIARCLAVE_VAL_COINCIDEN', N'The passwords do not match', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1280, 2, N'CAMBIARCLAVE_BTN_GUARDAR', N'Change password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1281, 2, N'CAMBIARCLAVE_MSG_OK', N'Password changed. Use the new one next time you sign in.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1282, 2, N'USUARIOS_SUB', N'System access and assigned permissions', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1283, 2, N'USUARIOS_BTN_NUEVO', N'New user', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1284, 2, N'USUARIOS_BTN_CREAR', N'Create user', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1285, 2, N'USUARIOS_BTN_DESBLOQUEAR', N'Unlock', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1286, 2, N'USUARIOS_COL_USUARIO', N'User', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1287, 2, N'USUARIOS_COL_ASIGNACIONES', N'Assignments', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1288, 2, N'USUARIOS_COL_ULTIMO_ACCESO', N'Last sign-in', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1289, 2, N'USUARIOS_LBL_BLOQUEADO', N'Locked', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1290, 2, N'USUARIOS_LBL_SIN_ASIGNAR', N'Unassigned', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1291, 2, N'USUARIOS_VACIO', N'There are no users yet.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1292, 2, N'USUARIOS_TIT_NUEVO', N'New user', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1293, 2, N'USUARIOS_TIT_EDITAR', N'Edit: {0}', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1294, 2, N'USUARIOS_LBL_USUARIO', N'Username', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1295, 2, N'USUARIOS_LBL_EMAIL', N'Email', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1296, 2, N'USUARIOS_LBL_CONTRASENA', N'Password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1297, 2, N'USUARIOS_LBL_AYUDA_CONTRASENA', N'At least 8 characters, with uppercase, lowercase, a digit and a symbol.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1298, 2, N'USUARIOS_LBL_AYUDA_CONTRASENA_EDITAR', N'Leave it blank to keep the current password.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1299, 2, N'USUARIOS_VAL_USUARIO', N'Enter a username', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1300, 2, N'USUARIOS_VAL_USUARIO_FORMATO', N'Between 3 and 50 characters, no spaces', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1301, 2, N'USUARIOS_VAL_EMAIL', N'Enter an email', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1302, 2, N'USUARIOS_VAL_EMAIL_FORMATO', N'Invalid email', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1303, 2, N'USUARIOS_VAL_CONTRASENA', N'Enter a password', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1304, 2, N'USUARIOS_VAL_CONTRASENA_POLITICA', N'Does not meet the password policy', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1305, 2, N'USUARIOS_MSG_ACTUALIZADO', N'User updated.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1306, 2, N'USUARIOS_MSG_CREADO', N'User created.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1307, 2, N'USUARIOS_MSG_DESBLOQUEADO', N'User unlocked.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1308, 2, N'USUARIOS_MSG_BAJA', N'User deactivated.', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1309, 2, N'USUARIOS_PH_BUSCAR', N'Username or email', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1310, 2, N'USUARIOS_LBL_FILTRO_FAMILIA', N'Assigned family', N'USUARIOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1311, 2, N'FAMILIAS_TIT', N'Families', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1312, 2, N'FAMILIAS_SUB', N'Group permissions and other families', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1313, 2, N'FAMILIAS_BTN_NUEVA', N'New family', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1314, 2, N'FAMILIAS_BTN_CREAR', N'Create family', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1315, 2, N'FAMILIAS_COL_FAMILIA', N'Family', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1316, 2, N'FAMILIAS_COL_CONTENIDO', N'Contents', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1317, 2, N'FAMILIAS_COL_ORIGEN', N'Origin', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1318, 2, N'FAMILIAS_LBL_COMPONENTES', N'{0} components', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1319, 2, N'FAMILIAS_LBL_PERMISOS', N'{0} permissions', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1320, 2, N'FAMILIAS_LBL_SISTEMA', N'System', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1321, 2, N'FAMILIAS_LBL_PROPIA', N'Custom', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1322, 2, N'FAMILIAS_VACIO', N'There are no families yet.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1323, 2, N'FAMILIAS_TIT_NUEVA', N'New family', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1324, 2, N'FAMILIAS_TIT_EDITAR', N'Edit: {0}', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1325, 2, N'FAMILIAS_VAL_NOMBRE', N'Enter a name', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1326, 2, N'FAMILIAS_LBL_PATENTES', N'Permissions', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1327, 2, N'FAMILIAS_LBL_SIN_FAMILIAS', N'There are no other families available.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1328, 2, N'FAMILIAS_LBL_PERMISOS_OTORGA', N'Permissions granted', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1329, 2, N'FAMILIAS_LBL_SIN_PERMISOS', N'None granted yet.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1330, 2, N'FAMILIAS_MSG_ACTUALIZADA', N'Family updated.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1331, 2, N'FAMILIAS_MSG_CREADA', N'Family created. Edit it to assign permissions.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1332, 2, N'FAMILIAS_MSG_BAJA', N'Family deactivated.', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1333, 2, N'FAMILIAS_PH_NOMBRE', N'Auditor', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1334, 2, N'FAMILIAS_PH_BUSCAR', N'Family name or permission code', N'FAMILIAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1335, 2, N'BITACORA_TIT', N'System audit log', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1336, 2, N'BITACORA_LBL_FILTROS', N'Filters', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1337, 2, N'BITACORA_LBL_DESDE', N'From', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1338, 2, N'BITACORA_LBL_HASTA', N'To (exclusive)', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1339, 2, N'BITACORA_VAL_RANGO', N'Invalid date range', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1340, 2, N'BITACORA_LBL_SEVERIDAD', N'Severity', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1341, 2, N'BITACORA_LBL_TODAS', N'(all)', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1342, 2, N'BITACORA_LBL_TIPO_EVENTO', N'Event type', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1343, 2, N'BITACORA_LBL_TODOS', N'(all)', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1344, 2, N'BITACORA_LBL_MODULO', N'Module', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1345, 2, N'BITACORA_LBL_USUARIO_ID', N'User (id)', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1346, 2, N'BITACORA_VAL_USUARIO_ID', N'Invalid id', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1347, 2, N'BITACORA_BTN_FILTRAR', N'Filter', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1348, 2, N'BITACORA_LBL_EVENTOS', N'Events', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1349, 2, N'BITACORA_LBL_TOTAL', N'{0} event(s) - page {1}', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1350, 2, N'BITACORA_COL_TIPO', N'Type', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1351, 2, N'BITACORA_COL_USUARIO', N'User', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1352, 2, N'BITACORA_COL_IP', N'IP', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1353, 2, N'BITACORA_VACIO', N'No events match the applied filters.', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1354, 2, N'BITACORA_LBL_EXPORTAR', N'Export to PDF', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1355, 2, N'BITACORA_LBL_DIAS', N'Last days', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1356, 2, N'BITACORA_AYUDA_DIAS', N'Downloads every event from the given number of days, counting today (1 = today only, up to 365).', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1357, 2, N'BITACORA_BTN_PDF', N'Download PDF', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1358, 2, N'BITACORA_VAL_DIAS', N'Enter a number of days between 1 and 365.', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1359, 2, N'BITACORA_PDF_TITULO', N'System audit log', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1360, 2, N'BITACORA_PDF_RANGO', N'Last {0} day(s): from {1} to {2}', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1361, 2, N'BITACORA_PDF_TOTAL', N'{0} event(s)', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1362, 2, N'BITACORA_PDF_GENERADO', N'Generated by {0}', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1363, 2, N'BITACORA_PDF_TRUNCADO', N'Showing the {0} most recent events. Request fewer days to see the rest.', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1364, 2, N'BITACORA_PDF_PIE', N'InsurMaster · System audit log · Generated on {0}', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1365, 2, N'BITACORA_PDF_PAGINA', N'Page {0} of {1}', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1366, 2, N'BACKUP_TIT', N'Backup and restore', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1367, 2, N'BACKUP_LBL_DIRECTORIO', N'Destination folder', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1368, 2, N'BACKUP_VAL_RUTA', N'Path is required', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1369, 2, N'BACKUP_VAL_RUTA_FORMATO', N'Invalid path', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1370, 2, N'BACKUP_BTN_EJECUTAR', N'Run backup', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1371, 2, N'BACKUP_CONFIRMAR_BACKUP', N'Run the backup now?', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1372, 2, N'BACKUP_LBL_HISTORIAL', N'History', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1373, 2, N'BACKUP_BTN_REFRESCAR', N'Refresh', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1374, 2, N'BACKUP_COL_TIPO', N'Type', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1375, 2, N'BACKUP_COL_TAMANO', N'Size', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1376, 2, N'BACKUP_COL_ARCHIVO', N'File', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1377, 2, N'BACKUP_COL_USUARIO', N'User', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1378, 2, N'BACKUP_BTN_RESTAURAR', N'Restore', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1379, 2, N'BACKUP_CONFIRMAR_RESTORE', N'This replaces the current database with this backup and disconnects every user. This action cannot be undone. Continue?', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1380, 2, N'BACKUP_VACIO', N'No backups.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1381, 2, N'BACKUP_MSG_OK', N'Backup completed at: {0}', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1382, 2, N'BACKUP_MSG_ERROR', N'Error: {0}', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1383, 2, N'BACKUP_MSG_RESTORE_OK', N'Restore completed from: {0}. Signing out and back in is recommended.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1384, 2, N'BACKUP_MSG_RESTORE_ERROR', N'Restore error: {0}', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1385, 2, N'BACKUP_MSG_LISTAR_ERROR', N'Error listing backups: {0}', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1386, 2, N'BACKUP_LBL_ULTIMO', N'Last backup: {0} ({1}).', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1387, 2, N'BACKUP_LBL_SIN_BACKUPS', N'No backup has been made yet.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1388, 2, N'BACKUP_LBL_PROXIMO', N'Next automatic backup: {0} (at least one every 24 h).', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1389, 2, N'BACKUP_LBL_PROXIMO_YA', N'The automatic backup will run at the next check (within the hour).', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1390, 2, N'BACKUP_HACE_MENOS_MINUTO', N'less than a minute ago', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1391, 2, N'BACKUP_HACE_MINUTOS', N'{0} minute(s) ago', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1392, 2, N'BACKUP_HACE_HORAS', N'{0} hour(s) ago', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1393, 2, N'BACKUP_HACE_DIAS', N'{0} day(s) ago', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1394, 2, N'BACKUP_MSG_AUTO_OK', N'Automatic backup completed at: {0}. The previous backup was made {1}.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1395, 2, N'BACKUP_MSG_AUTO_PRIMERO', N'Automatic backup completed at: {0}. It is the first recorded backup.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1396, 2, N'BACKUP_MSG_AUTO_SALTEADO', N'No backup was made at sign-in: the last one was made {0} and at most one is made every {1} minutes.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1397, 2, N'BACKUP_LBL_INTERVALO_LOGIN', N'Sign-in backup: at most one every', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1398, 2, N'BACKUP_LBL_MINUTOS', N'minutes', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1399, 2, N'BACKUP_AYUDA_INTERVALO_LOGIN', N'0 = on every sign-in. Automatic backups rotate over 7 files, one per weekday (auto_lunes.bak … auto_domingo.bak): each keeps that day''s latest backup. Manual backups are never overwritten.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1400, 2, N'BACKUP_BTN_GUARDAR_INTERVALO', N'Save', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1401, 2, N'BACKUP_MSG_INTERVALO_OK', N'Interval saved: at most one sign-in backup every {0} minutes.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1402, 2, N'BACKUP_VAL_INTERVALO', N'Enter a number of minutes between 0 and 1440.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1403, 2, N'BACKUP_MSG_AUTO_OK_USUARIO', N'An automatic database backup was made. The previous one was made {0}.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1404, 2, N'BACKUP_MSG_AUTO_PRIMERO_USUARIO', N'An automatic database backup was made (the first one recorded).', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1405, 2, N'BACKUP_MSG_AUTO_ERROR_USUARIO', N'The automatic database backup could not be made. Let the webmaster know.', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1406, 2, N'BACKUP_MSG_AUTO_ERROR', N'The automatic backup could not be completed: {0}', N'BACKUP', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1407, 2, N'DASHBOARD_TIT', N'Dashboard', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1408, 2, N'DASHBOARD_LBL_BIENVENIDO', N'Welcome', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1409, 2, N'DASHBOARD_LBL_INTEGRIDAD', N'Integrity compromised', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1410, 2, N'DASHBOARD_COL_DONDE', N'Where', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1411, 2, N'DASHBOARD_COL_QUE_PASO', N'What happened', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1412, 2, N'DASHBOARD_LBL_DETALLE', N'Technical details', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1413, 2, N'DASHBOARD_BTN_ACEPTAR', N'Accept changes', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1414, 2, N'DASHBOARD_CONFIRMAR_ACEPTAR', N'Accept the current data as correct?', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1415, 2, N'DASHBOARD_LBL_CLIENTES_DESC', N'Manage and look up customers', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1416, 2, N'DASHBOARD_LBL_COTIZACIONES_DESC', N'Create quotes (individual or fleet) and review existing ones', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1417, 2, N'DASHBOARD_BTN_VER_COTIZACIONES', N'View quotes', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1418, 2, N'DASHBOARD_GRAF_MES', N'Quotes and issued policies per month', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1419, 2, N'DASHBOARD_GRAF_MES_COT', N'Quotes per month', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1420, 2, N'DASHBOARD_GRAF_MES_POL', N'Issued policies per month', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1421, 2, N'DASHBOARD_GRAF_MES_SUB', N'Last {0} months', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1422, 2, N'DASHBOARD_GRAF_ZONA', N'Customers by zone', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1423, 2, N'DASHBOARD_GRAF_ZONA_SUB', N'Active customers', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1424, 2, N'DASHBOARD_LBL_POLIZAS_EMITIDAS', N'Issued policies', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1425, 2, N'DASHBOARD_LBL_SIN_ZONA', N'No zone', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1426, 2, N'DASHBOARD_VER_DATOS', N'View data as a table', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1427, 2, N'DASHBOARD_COL_MES', N'Month', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1428, 2, N'DASHBOARD_KPI_CLIENTES', N'Active customers', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1429, 2, N'DASHBOARD_KPI_COTIZACIONES', N'Open quotes', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1430, 2, N'DASHBOARD_KPI_POLIZAS', N'Active policies', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1431, 2, N'DASHBOARD_KPI_PRIMA', N'Premium of active policies', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1432, 2, N'DASHBOARD_KPI_BACKUP', N'Last backup', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1433, 2, N'DASHBOARD_LBL_ACCESOS', N'Quick access', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1434, 2, N'DASHBOARD_LBL_ACTIVIDAD', N'Recent activity', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1435, 2, N'DASHBOARD_BTN_VER_BITACORA', N'View full audit log', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1436, 2, N'DASHBOARD_LBL_POLIZAS_DESC', N'Issue, endorse and look up policies', N'DASHBOARD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1437, 2, N'ERROR_TIT', N'Error - InsurMaster', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1438, 2, N'ERROR_LBL_TITULO', N'An error occurred', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1439, 2, N'ERROR_MSG_DEFAULT', N'Please try again.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1440, 2, N'ERROR_MSG_CARACTERES', N'Some of the data contains characters that are not allowed (for example, < or >). Go back, fix it and try again.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1441, 2, N'ERROR_MSG_ARCHIVO_GRANDE', N'The file is too large: the maximum is 4 MB.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1442, 2, N'ERROR_MSG_DATO_LARGO', N'Some of the data is too long. Shorten it and try again.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1443, 2, N'ERROR_MSG_INESPERADO', N'An unexpected error occurred. Please try again.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1444, 2, N'ERROR_BTN_INICIO', N'Back to home', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1445, 2, N'NOENCONTRADO_TIT', N'Page not found - InsurMaster', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1446, 2, N'NOENCONTRADO_LBL_TITULO', N'Page not found', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1447, 2, N'NOENCONTRADO_MSG', N'The address you entered does not exist or has been moved.', N'ERROR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1448, 2, N'MANTENIMIENTO_TIT', N'System under maintenance', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1449, 2, N'MANTENIMIENTO_SUB', N'The service is not available right now.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1450, 2, N'MANTENIMIENTO_LBL_DETECTADO', N'What was detected', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1451, 2, N'MANTENIMIENTO_COL_DONDE', N'Where', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1452, 2, N'MANTENIMIENTO_COL_QUE_PASO', N'What happened', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1453, 2, N'MANTENIMIENTO_LBL_RECALCULAR', N'Recalculate check digits', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1454, 2, N'MANTENIMIENTO_LBL_RECALCULAR_DESC', N'Accept the current data as correct.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1455, 2, N'MANTENIMIENTO_BTN_RECALCULAR', N'Recalculate', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1456, 2, N'MANTENIMIENTO_CONFIRMAR_RECALCULAR', N'Accept the current data as correct?', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1457, 2, N'MANTENIMIENTO_LBL_RESTAURAR', N'Restore from backup', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1458, 2, N'MANTENIMIENTO_COL_TIPO', N'Type', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1459, 2, N'MANTENIMIENTO_COL_TAMANO', N'Size', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1460, 2, N'MANTENIMIENTO_COL_ARCHIVO', N'File', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1461, 2, N'MANTENIMIENTO_BTN_RESTAURAR', N'Restore', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1462, 2, N'MANTENIMIENTO_CONFIRMAR_RESTORE', N'This replaces the current database with this backup and disconnects every user. This action cannot be undone. Continue?', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1463, 2, N'MANTENIMIENTO_VACIO', N'No backups available.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1464, 2, N'MANTENIMIENTO_BTN_CERRAR_SESION', N'Sign out', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1465, 2, N'MANTENIMIENTO_MSG_RECALCULO_PENDIENTE', N'The baseline was recalculated but inconsistencies remain.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1466, 2, N'MANTENIMIENTO_MSG_RESTORE_PENDIENTE', N'Restore completed but inconsistencies remain.', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1467, 2, N'MANTENIMIENTO_MSG_RESTORE_ERROR', N'Restore error: {0}', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1468, 2, N'MANTENIMIENTO_MSG_LISTAR_ERROR', N'Backups could not be listed: {0}', N'MANTENIMIENTO', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1469, 2, N'CLIENTES_TIT', N'Customers', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1470, 2, N'CLIENTES_SUB', N'Policy and quote holders', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1471, 2, N'CLIENTES_BTN_NUEVO', N'New customer', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1472, 2, N'CLIENTES_BTN_CREAR', N'Create customer', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1473, 2, N'CLIENTES_BTN_VEHICULOS', N'Vehicles', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1474, 2, N'CLIENTES_BTN_RENAPER', N'Check RENAPER', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1475, 2, N'CLIENTES_BTN_EXPORTAR', N'Export XML', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1476, 2, N'CLIENTES_CONFIRMAR_EXPORTAR_TODOS', N'No filter is applied: you are about to export all customers. Continue?', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1477, 2, N'CLIENTES_BTN_IMPORTAR', N'Import XML', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1478, 2, N'CLIENTES_BTN_CONFIRMAR_IMPORTAR', N'Import', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1479, 2, N'CLIENTES_TIT_IMPORTAR', N'Import customers', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1480, 2, N'CLIENTES_LBL_ARCHIVO_XML', N'XML file', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1481, 2, N'CLIENTES_MSG_IMPORTAR_SIN_ARCHIVO', N'Select an XML file.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1482, 2, N'CLIENTES_MSG_IMPORTADOS', N'{0} customers imported.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1483, 2, N'CLIENTES_COL_DNI', N'ID number', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1484, 2, N'CLIENTES_COL_EDAD', N'Age', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1485, 2, N'CLIENTES_COL_EMAIL', N'Email', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1486, 2, N'CLIENTES_COL_ACCIONES', N'Actions', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1487, 2, N'CLIENTES_VACIO', N'No customers registered.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1488, 2, N'CLIENTES_TIT_NUEVO', N'New customer', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1489, 2, N'CLIENTES_TIT_EDITAR', N'Edit customer #{0}', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1490, 2, N'CLIENTES_LBL_APELLIDO', N'Last name', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1491, 2, N'CLIENTES_LBL_FECHA_NAC', N'Date of birth', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1492, 2, N'CLIENTES_LBL_TELEFONO', N'Phone', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1493, 2, N'CLIENTES_LBL_DIRECCION', N'Address', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1494, 2, N'CLIENTES_LBL_ZONA', N'Zone', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1495, 2, N'CLIENTES_LBL_SELECCIONE_ZONA', N'Select a zone', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1496, 2, N'CLIENTES_LBL_SINIESTROS', N'Number of claims', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1497, 2, N'CLIENTES_LBL_ANTECEDENTES', N'Negative record', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1498, 2, N'CLIENTES_LBL_APROBACION', N'Requires special approval', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1499, 2, N'CLIENTES_VAL_DNI', N'ID number is required', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1500, 2, N'CLIENTES_VAL_DNI_FORMATO', N'Invalid ID number', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora));
    INSERT INTO Traduccion (Id, IdiomaId, Clave, Texto, Modulo, FechaCreacion) VALUES
        (1501, 2, N'CLIENTES_VAL_NOMBRE', N'First name is required', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1502, 2, N'CLIENTES_VAL_NOMBRE_FORMATO', N'Invalid first name', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1503, 2, N'CLIENTES_VAL_APELLIDO', N'Last name is required', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1504, 2, N'CLIENTES_VAL_APELLIDO_FORMATO', N'Invalid last name', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1505, 2, N'CLIENTES_VAL_FECHA_NAC', N'Date is required', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1506, 2, N'CLIENTES_VAL_EDAD', N'Age must be between 18 and 120', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1507, 2, N'CLIENTES_VAL_EMAIL_FORMATO', N'Invalid email', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1508, 2, N'CLIENTES_VAL_TELEFONO_FORMATO', N'Invalid phone number', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1509, 2, N'CLIENTES_VAL_SINIESTROS', N'Between 0 and 100', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1510, 2, N'CLIENTES_MSG_GUARDADO', N'Customer saved.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1511, 2, N'CLIENTES_MSG_BAJA', N'Customer deactivated.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1512, 2, N'CLIENTES_MSG_RENAPER_SIN_DNI', N'Enter the ID number to check.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1513, 2, N'CLIENTES_MSG_RENAPER_NO_ENCONTRADO', N'The ID number is not in the registry.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1514, 2, N'CLIENTES_MSG_RENAPER_FALLECIDO', N'The holder is registered as deceased.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1515, 2, N'CLIENTES_MSG_RENAPER_VERIFICADO', N'Identity verified.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1516, 2, N'CLIENTES_MSG_RENAPER_NO_DISPONIBLE', N'The lookup service is not available.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1517, 2, N'CLIENTES_MSG_SIN_VALIDAR_NO_ENCONTRADO', N'It is not validated because the ID is not in the registry: quoting is not allowed.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1518, 2, N'CLIENTES_MSG_SIN_VALIDAR_FALLECIDO', N'It is not validated because the holder is recorded as deceased: quoting is not allowed.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1519, 2, N'CLIENTES_MSG_SIN_VALIDAR_SIN_SERVICIO', N'It is not validated because the identity service did not respond. Edit and save it again to retry.', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1520, 2, N'CLIENTES_PH_BUSCAR', N'Last name, first name, ID or email', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1521, 2, N'CLIENTES_LBL_FILTRO_VALIDADO', N'RENAPER validated', N'CLIENTES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1522, 2, N'VEHICULOS_TIT', N'Vehicles', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1523, 2, N'VEHICULOS_SUB', N'Insured units per customer', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1524, 2, N'VEHICULOS_BTN_NUEVO', N'New vehicle', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1525, 2, N'VEHICULOS_BTN_CREAR', N'Create vehicle', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1526, 2, N'VEHICULOS_COL_PATENTE', N'License plate', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1527, 2, N'VEHICULOS_COL_TIPO', N'Type', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1528, 2, N'VEHICULOS_COL_VALOR', N'Insured value', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1529, 2, N'VEHICULOS_COL_ACCIONES', N'Actions', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1530, 2, N'VEHICULOS_VACIO', N'No vehicles for this customer.', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1531, 2, N'VEHICULOS_TIT_NUEVO', N'New vehicle', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1532, 2, N'VEHICULOS_TIT_EDITAR', N'Edit vehicle #{0}', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1533, 2, N'VEHICULOS_LBL_MARCA', N'Make', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1534, 2, N'VEHICULOS_LBL_MODELO', N'Model', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1535, 2, N'VEHICULOS_LBL_ANIO', N'Year of manufacture', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1536, 2, N'VEHICULOS_LBL_MOTOR', N'Engine number', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1537, 2, N'VEHICULOS_LBL_CHASIS', N'Chassis number', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1538, 2, N'VEHICULOS_LBL_VALOR_MERCADO', N'Market value', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1539, 2, N'VEHICULOS_VAL_PATENTE', N'License plate is required', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1540, 2, N'VEHICULOS_VAL_PATENTE_FORMATO', N'Invalid license plate', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1541, 2, N'VEHICULOS_VAL_MARCA', N'Make is required', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1542, 2, N'VEHICULOS_VAL_MARCA_FORMATO', N'Invalid make', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1543, 2, N'VEHICULOS_VAL_MODELO', N'Model is required', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1544, 2, N'VEHICULOS_VAL_MODELO_FORMATO', N'Invalid model', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1545, 2, N'VEHICULOS_VAL_ANIO', N'Year is required', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1546, 2, N'VEHICULOS_VAL_ANIO_RANGO', N'Year out of range (1950 to next year)', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1547, 2, N'VEHICULOS_VAL_MOTOR_FORMATO', N'Invalid engine number', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1548, 2, N'VEHICULOS_VAL_CHASIS_FORMATO', N'Invalid chassis number', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1549, 2, N'VEHICULOS_VAL_VALOR', N'Market value is required', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1550, 2, N'VEHICULOS_VAL_VALOR_NUMERO', N'Must be a valid number', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1551, 2, N'VEHICULOS_VAL_VALOR_MAYOR', N'Must be greater than 0', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1552, 2, N'VEHICULOS_MSG_GUARDADO', N'Vehicle saved.', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1553, 2, N'VEHICULOS_MSG_BAJA', N'Vehicle deactivated.', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1554, 2, N'VEHICULOS_PH_BUSCAR', N'Plate, make, model, engine or chassis', N'VEHICULOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1555, 2, N'COTIZACIONES_TIT', N'Quotes', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1556, 2, N'COTIZACIONES_BTN_NUEVA', N'New quote', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1557, 2, N'COTIZACIONES_COL_NUMERO', N'Number', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1558, 2, N'COTIZACIONES_COL_CLIENTE', N'Customer', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1559, 2, N'COTIZACIONES_COL_PRODUCTO', N'Product', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1560, 2, N'COTIZACIONES_COL_VIGENTE', N'Valid until', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1561, 2, N'COTIZACIONES_COL_PRIMA', N'Premium', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1562, 2, N'COTIZACIONES_BTN_EMITIR', N'Issue', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1563, 2, N'COTIZACIONES_VACIO', N'No quotes.', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1564, 2, N'COTIZACIONES_EST_ACTIVA', N'Active', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1565, 2, N'COTIZACIONES_EST_CONVERTIDA', N'Converted', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1566, 2, N'COTIZACIONES_EST_VENCIDA', N'Expired', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1567, 2, N'COTIZACIONES_EST_CANCELADA', N'Cancelled', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1568, 2, N'COTIZACIONES_PH_BUSCAR', N'Number, customer or product', N'COTIZACIONES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1569, 2, N'POLIZAS_TIT', N'Policies', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1570, 2, N'POLIZAS_TIT_EMITIR', N'Issue policy', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1571, 2, N'POLIZAS_LBL_COTIZACION', N'Quote', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1572, 2, N'POLIZAS_LBL_FORMA_PAGO', N'Payment method', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1573, 2, N'POLIZAS_VAL_FORMA_PAGO', N'Select a payment method', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1574, 2, N'POLIZAS_LBL_LISTADO', N'List', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1575, 2, N'POLIZAS_COL_NUMERO', N'Number', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1576, 2, N'POLIZAS_COL_CLIENTE', N'Customer', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1577, 2, N'POLIZAS_COL_PRODUCTO', N'Product', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1578, 2, N'POLIZAS_COL_PRIMA', N'Premium', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1579, 2, N'POLIZAS_COL_INICIO', N'Start', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1580, 2, N'POLIZAS_COL_FIN', N'End', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1581, 2, N'POLIZAS_COL_ACCIONES', N'Actions', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1582, 2, N'POLIZAS_BTN_DETALLE', N'Details', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1583, 2, N'POLIZAS_VACIO', N'No policies issued.', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1584, 2, N'POLIZAS_MSG_COT_NO_ENCONTRADA', N'Quote not found', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1585, 2, N'POLIZAS_MSG_EMITIDA', N'Policy {0} issued.', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1586, 2, N'POLIZAS_PH_BUSCAR', N'Number, customer or product', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1587, 2, N'POLIZAS_LBL_FILTRO_VIGENTE_AL', N'In force on', N'POLIZAS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1588, 2, N'POLIZADETALLE_TIT', N'Policy details', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1589, 2, N'POLIZADETALLE_LBL_POLIZA', N'Policy', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1590, 2, N'POLIZADETALLE_LBL_INFORMACION', N'Information', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1591, 2, N'POLIZADETALLE_COL_COBERTURA', N'Coverage', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1592, 2, N'POLIZADETALLE_COL_VIGENCIA', N'Term', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1593, 2, N'POLIZADETALLE_COL_VEHICULO', N'Vehicle', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1594, 2, N'POLIZADETALLE_LBL_VEH_ACTIVO', N'ACTIVE', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1595, 2, N'POLIZADETALLE_LBL_VEH_BAJA', N'REMOVED {0}', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1596, 2, N'POLIZADETALLE_BTN_BAJA_VEH', N'Remove', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1597, 2, N'POLIZADETALLE_CONFIRMAR_BAJA_VEH', N'Remove this vehicle from the fleet?', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1598, 2, N'POLIZADETALLE_LBL_DOCUMENTO', N'Document', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1599, 2, N'POLIZADETALLE_BTN_PDF', N'Download PDF', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1600, 2, N'POLIZADETALLE_END_SUSPENDER', N'Suspend / Reactivate', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1601, 2, N'POLIZADETALLE_LBL_MOTIVO_SUSP', N'Reason (suspension)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1602, 2, N'POLIZADETALLE_VAL_MOTIVO', N'Enter the reason', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1603, 2, N'POLIZADETALLE_BTN_SUSPENDER', N'Suspend', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1604, 2, N'POLIZADETALLE_BTN_REACTIVAR', N'Reactivate', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1605, 2, N'POLIZADETALLE_BTN_CAMBIAR_COB', N'Change coverage', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1606, 2, N'POLIZADETALLE_VAL_COBERTURA', N'Select a coverage', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1607, 2, N'POLIZADETALLE_BTN_RENOVAR', N'Renew', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1608, 2, N'POLIZADETALLE_LBL_MESES', N'Additional months', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1609, 2, N'POLIZADETALLE_VAL_MESES', N'Enter the months', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1610, 2, N'POLIZADETALLE_VAL_MESES_RANGO', N'Between 1 and 24 months', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1611, 2, N'POLIZADETALLE_LBL_PRIMA_ANUAL', N'Annual premium', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1612, 2, N'POLIZADETALLE_LBL_TOTAL_PERIODO', N'Total for the term ({0} months)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1613, 2, N'POLIZADETALLE_LBL_PRIMA_AUTO', N'The vehicle premium is calculated by the system using the policy''s product, coverage and factors.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1614, 2, N'POLIZADETALLE_END_ALTA_VEH', N'Add vehicle to fleet', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1615, 2, N'POLIZADETALLE_VAL_VEHICULO', N'Select a vehicle', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1616, 2, N'POLIZADETALLE_BTN_AGREGAR_VEH', N'Add vehicle', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1617, 2, N'POLIZADETALLE_BTN_CANCELAR_POL', N'Cancel policy', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1618, 2, N'POLIZADETALLE_LBL_MOTIVO_CANC', N'Reason (required)', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1619, 2, N'POLIZADETALLE_CONFIRMAR_CANCELAR', N'Permanently cancel this policy?', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1620, 2, N'POLIZADETALLE_LBL_VERSIONES', N'Version history', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1621, 2, N'POLIZADETALLE_COL_REV', N'Rev', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1622, 2, N'POLIZADETALLE_COL_ENDOSO', N'Endorsement', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1623, 2, N'POLIZADETALLE_COL_AJUSTE', N'Adjustment', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1624, 2, N'POLIZADETALLE_COL_MOTIVO', N'Reason', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1625, 2, N'POLIZADETALLE_VERSIONES_VACIO', N'No versions.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1626, 2, N'POLIZADETALLE_LBL_ENDOSOS', N'Endorsement history', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1627, 2, N'POLIZADETALLE_COL_ANTES', N'Before', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1628, 2, N'POLIZADETALLE_COL_DESPUES', N'After', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1629, 2, N'POLIZADETALLE_COL_REVERTIDO', N'Reverted', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1630, 2, N'POLIZADETALLE_ENDOSOS_VACIO', N'No endorsements recorded.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1631, 2, N'POLIZADETALLE_MSG_VEH_BAJA', N'Vehicle removed from the policy.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1632, 2, N'POLIZADETALLE_MSG_SUSPENDIDA', N'Policy suspended.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1633, 2, N'POLIZADETALLE_MSG_REACTIVADA', N'Policy reactivated.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1634, 2, N'POLIZADETALLE_MSG_CANCELADA', N'Policy cancelled.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1635, 2, N'POLIZADETALLE_MSG_RENOVADA', N'Policy renewed for {0} months.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1636, 2, N'POLIZADETALLE_MSG_COB_CAMBIADA', N'Coverage changed and premium recalculated.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1637, 2, N'POLIZADETALLE_MSG_VEH_AGREGADO', N'Vehicle added to the policy.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1638, 2, N'POLIZADETALLE_MOTIVO_BAJA_VEH', N'Removed by endorsement', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1639, 2, N'POLIZADETALLE_MSG_SIN_PERMISO', N'You do not have permission to make endorsements.', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1640, 2, N'COTIZAR_LBL_DATOS', N'Details', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1641, 2, N'COTIZAR_LBL_SELECCIONE', N'-- Select --', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1642, 2, N'COTIZAR_VAL_CLIENTE', N'Select a customer', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1643, 2, N'COTIZAR_VAL_PRODUCTO', N'Select a product', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1644, 2, N'COTIZAR_LBL_COBERTURA', N'Coverage type', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1645, 2, N'COTIZAR_VAL_COBERTURA', N'Select a coverage', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1646, 2, N'COTIZAR_LBL_VIGENCIA', N'Term (months)', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1647, 2, N'COTIZAR_LBL_MESES', N'{0} months', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1648, 2, N'COTIZAR_LBL_VEHICULOS', N'Vehicles to insure (fleet)', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1649, 2, N'COTIZAR_LBL_SIN_VEHICULOS', N'This customer has no vehicles registered.', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1650, 2, N'COTIZAR_BTN_CARGAR_VEHICULOS', N'Add vehicles', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1651, 2, N'COTIZAR_VAL_VEHICULOS', N'Select at least one vehicle', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1652, 2, N'COTIZAR_LBL_DESCUENTOS', N'Discounts to apply (optional)', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1653, 2, N'COTIZAR_LBL_ESCALONADO', N'tiered {0}%/{1}%', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1654, 2, N'COTIZAR_BTN_CALCULAR', N'Calculate quote', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1655, 2, N'COTIZAR_LBL_DETALLE_VEH', N'Breakdown by vehicle', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1656, 2, N'COTIZAR_COL_F_ANTIG', N'Age f.', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1657, 2, N'COTIZAR_COL_F_TIPO', N'Type f.', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1658, 2, N'COTIZAR_COL_F_ZONA', N'Zone f.', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1659, 2, N'COTIZAR_LBL_FACTOR_CLIENTE', N'Customer factor', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1660, 2, N'COTIZAR_LBL_ANTECEDENTES', N'Record', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1661, 2, N'COTIZAR_LBL_HISTORIAL', N'History', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1662, 2, N'COTIZAR_LBL_TOTAL', N'Total', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1663, 2, N'COTIZAR_LBL_DESC_APLICADOS', N'Applied discounts', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1664, 2, N'COTIZAR_COL_MONTO', N'Amount', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1665, 2, N'COTIZAR_DESC_VACIO', N'No discounts applied.', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1666, 2, N'COTIZAR_LBL_PRIMA_BASE', N'Base premium', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1667, 2, N'COTIZAR_LBL_TOTAL_DESC', N'Total discounts', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1668, 2, N'COTIZAR_LBL_PRIMA_FINAL', N'Final premium (annual)', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1669, 2, N'COTIZAR_LBL_TOTAL_PERIODO', N'Total for a {0}-month term: {1}', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1670, 2, N'COTIZAR_BTN_EMITIR', N'Issue policy from this quote', N'COTIZAR', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1671, 2, N'ERR_CLIENTE_DNI_DUPLICADO', N'ID number already registered', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1672, 2, N'ERR_CLIENTE_DNI_REQUERIDO', N'ID number is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1673, 2, N'ERR_CLIENTE_NOMBRE_REQUERIDO', N'First name is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1674, 2, N'ERR_CLIENTE_APELLIDO_REQUERIDO', N'Last name is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1675, 2, N'ERR_CLIENTE_SINIESTROS', N'Invalid number of claims', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1676, 2, N'ERR_CLIENTE_XML_INVALIDO', N'The file is not a valid customer XML', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1677, 2, N'ERR_CLIENTE_XML_VACIO', N'The file contains no customers', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1678, 2, N'ERR_CLIENTE_XML_NINGUNO', N'No customers were imported. {0}', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1679, 2, N'ERR_CLIENTE_XML_FILA', N'Customer {0}: {1}', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1680, 2, N'ERR_CLIENTE_XML_DNI_REPETIDO', N'ID number {0} appears more than once in the file', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1681, 2, N'ERR_CLIENTE_XML_DNI_REGISTRADO', N'ID number {0} is already registered to an active customer', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1682, 2, N'ERR_CLIENTE_XML_FALTA_CAMPO', N'field {0} is missing', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1683, 2, N'ERR_CLIENTE_XML_CAMPO_VACIO', N'{0} is empty', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1684, 2, N'ERR_CLIENTE_XML_BOOLEANO', N'{0} must be true or false', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1685, 2, N'ERR_CLIENTE_XML_DNI', N'invalid ID number', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1686, 2, N'ERR_CLIENTE_XML_NOMBRE', N'invalid first name', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1687, 2, N'ERR_CLIENTE_XML_APELLIDO', N'invalid last name', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1688, 2, N'ERR_CLIENTE_XML_EMAIL', N'invalid email', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1689, 2, N'ERR_CLIENTE_XML_TELEFONO', N'invalid phone number', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1690, 2, N'ERR_CLIENTE_XML_ZONA', N'zone {0} does not exist', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1691, 2, N'ERR_CLIENTE_XML_FECHA', N'FechaNacimiento must use the {0} format', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1692, 2, N'ERR_CLIENTE_XML_EDAD', N'age out of range (18 to 120)', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1693, 2, N'ERR_CLIENTE_XML_SINIESTROS', N'CantidadSiniestros must be an integer between 0 and 100', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1694, 2, N'ERR_CATALOGO_DUPLICADO', N'A record with that name or code already exists: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1695, 2, N'ERR_VEHICULO_TIPO_ASEGURADO', N'The type cannot be changed between motorcycle and car: the vehicle is insured under policy {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1696, 2, N'ERR_VEHICULO_PATENTE_DUPLICADA', N'License plate already registered', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1697, 2, N'ERR_VEHICULO_PATENTE', N'License plate is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1698, 2, N'ERR_VEHICULO_MARCA', N'Make is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1699, 2, N'ERR_VEHICULO_MODELO', N'Model is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1700, 2, N'ERR_VEHICULO_ANIO', N'Invalid year of manufacture', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1701, 2, N'ERR_VEHICULO_CLIENTE', N'Customer is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1702, 2, N'ERR_VEHICULO_VALOR', N'Market value is required and must be greater than 0', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1703, 2, N'ERR_VEHICULO_SIN_PATENTE', N'Vehicle without a license plate', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1704, 2, N'ERR_VEHICULO_SIN_CLIENTE', N'Vehicle without a customer', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1705, 2, N'ERR_VEHICULO_YA_ASEGURADO', N'The vehicle is already insured under policy {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1706, 2, N'ERR_COBERTURA_NOMBRE', N'Name is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1707, 2, N'ERR_COBERTURA_PRIMA', N'Invalid base premium', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1708, 2, N'ERR_COBERTURA_PORCENTAJE', N'The premium percentage must be between 0 and 200', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1709, 2, N'ERR_PRODUCTO_NOMBRE', N'Name is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1710, 2, N'ERR_PRODUCTO_TIPO', N'Insurance type is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1711, 2, N'ERR_PRODUCTO_PRIMA', N'The base premium must be greater than 0', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1712, 2, N'ERR_PRODUCTO_EDADES', N'Invalid age range', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1713, 2, N'ERR_PRODUCTO_ANIO', N'Invalid minimum vehicle year', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1714, 2, N'ERR_FACTOR_CLAVE', N'Key is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1715, 2, N'ERR_FACTOR_MULTIPLICADOR', N'The multiplier must be greater than 0', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1716, 2, N'ERR_DESCUENTO_CODIGO', N'Code is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1717, 2, N'ERR_DESCUENTO_NOMBRE', N'Name is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1718, 2, N'ERR_DESCUENTO_VALOR', N'Invalid value', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1719, 2, N'ERR_DESCUENTO_PORCENTAJE', N'The percentage cannot exceed 100%', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1720, 2, N'ERR_COTIZACION_SIN_VEHICULOS', N'Select at least one vehicle.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1721, 2, N'ERR_COTIZACION_MAX_VEHICULOS', N'A quote can include up to 20 vehicles.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1722, 2, N'ERR_COTIZACION_VIGENCIA', N'The term must be between 1 and 24 months.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1723, 2, N'ERR_COTIZACION_CLIENTE', N'Customer not found or inactive.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1724, 2, N'ERR_COTIZACION_CLIENTE_NO_VALIDADO', N'The customer has not been validated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1725, 2, N'ERR_COTIZACION_PRODUCTO', N'Product not found or inactive.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1726, 2, N'ERR_COTIZACION_EDAD', N'Customer age ({0}) is outside the product range [{1}-{2}].', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1727, 2, N'ERR_COTIZACION_COBERTURA', N'Coverage type not found or inactive.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1728, 2, N'ERR_COTIZACION_VEHICULO', N'Vehicle #{0} not found or inactive.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1729, 2, N'ERR_COTIZACION_VEHICULO_AJENO', N'Vehicle {0} does not belong to the customer.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1730, 2, N'ERR_COTIZACION_VEHICULO_ANIO', N'Vehicle {0} ({1}) is older than the product''s minimum year ({2}).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1731, 2, N'ERR_COTIZACION_VEHICULO_ASEGURADO', N'Vehicle {0} is already insured under policy {1}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1732, 2, N'ERR_POLIZA_COTIZACION_NO_EXISTE', N'The quote does not exist', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1733, 2, N'ERR_POLIZA_COTIZACION_INACTIVA', N'The quote is not active', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1734, 2, N'ERR_POLIZA_COTIZACION_VENCIDA', N'The quote has expired', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1735, 2, N'ERR_POLIZA_NO_EXISTE', N'The policy does not exist', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1736, 2, N'ERR_ENDOSO_INVOKER', N'An invoker is required to undo.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1737, 2, N'ERR_ENDOSO_ACTIVAR_CANCELADA', N'A cancelled or voided policy cannot be activated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1738, 2, N'ERR_ENDOSO_POLIZA_CANCELADA', N'A cancelled policy cannot be modified.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1739, 2, N'ERR_ENDOSO_POLIZA_CANCELADA_ANULADA', N'A cancelled or voided policy cannot be modified.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1740, 2, N'ERR_ENDOSO_VEHICULO', N'Vehicle not found or inactive.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1741, 2, N'ERR_ENDOSO_VEHICULO_AJENO', N'The vehicle does not belong to the policyholder.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1742, 2, N'ERR_ENDOSO_VEHICULO_EN_FLOTA', N'The vehicle is already in the policy fleet.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1743, 2, N'ERR_ENDOSO_VEHICULO_NO_EN_POLIZA', N'The vehicle was not found in this policy.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1744, 2, N'ERR_ENDOSO_VEHICULO_YA_BAJA', N'The vehicle has already been removed.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1745, 2, N'ERR_ENDOSO_UNICO_VEHICULO', N'The only active vehicle on the policy cannot be removed. Cancel the policy instead if appropriate.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1746, 2, N'ERR_ENDOSO_COBERTURA_INVALIDA', N'Invalid coverage.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1747, 2, N'ERR_ENDOSO_MISMA_COBERTURA', N'The new coverage is the same as the current one.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1748, 2, N'ERR_ENDOSO_COBERTURA_NO_ENCONTRADA', N'Coverage not found.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1749, 2, N'ERR_ENDOSO_CANCELAR_MOTIVO', N'A reason is required to cancel.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1750, 2, N'ERR_ENDOSO_YA_CANCELADA', N'The policy is already cancelled.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1751, 2, N'ERR_ENDOSO_RENOVAR_MESES', N'Renewal months out of range (1-24).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1752, 2, N'ERR_ENDOSO_RENOVAR_TOPE', N'The policy cannot have more than {0} months of coverage ahead (it currently ends on {1}).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1753, 2, N'ERR_ENDOSO_ACTIVAR_NO_SUSPENDIDA', N'Only a suspended policy can be reactivated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1754, 2, N'ERR_ENDOSO_POLIZA_SUSPENDIDA', N'The policy is suspended: reactivate it before this endorsement.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1755, 2, N'ERR_ENDOSO_POLIZA_VENCIDA', N'The policy expired on {0}: it can only be renewed or cancelled.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1756, 2, N'ERR_COTIZACION_REQUIERE_APROBACION', N'This customer requires special approval: the quote must be made by a supervisor.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1757, 2, N'ERR_COTIZACION_DESCUENTO_APROBACION', N'The discount "{0}" requires approval: only a supervisor can apply it.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1758, 2, N'ERR_COTIZACION_PRODUCTO_SOLO_MOTO', N'Vehicle {0} is not a motorcycle and product {1} only covers motorcycles.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1759, 2, N'ERR_COTIZACION_PRODUCTO_SIN_MOTO', N'Vehicle {0} is a motorcycle and product {1} does not cover motorcycles.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1760, 2, N'ERR_CLIENTE_BAJA_CON_POLIZA', N'Cannot remove: the customer has policy {0} in force. Cancel it first.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1761, 2, N'ERR_POLIZA_MODIFICADA', N'The policy changed since you opened this page: another user modified it or the request was sent twice. The operation was not applied; check the current data.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1762, 2, N'ERR_REGISTRO_MODIFICADO', N'Another user changed this record while you were editing it. Close the form, open it again and redo your changes.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1763, 2, N'ERR_CLIENTE_INACTIVO', N'The customer has been removed. Reload the list.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1764, 2, N'ERR_CLIENTE_RIESGO_SIN_PERMISO', N'Only a supervisor or administrator can remove the special approval or negative history flags, or lower a customer''s claim count.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1765, 2, N'ERR_PRODUCTO_BAJA_CON_POLIZA', N'Cannot remove: policy {0} in force uses this product.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1766, 2, N'ERR_COBERTURA_BAJA_CON_POLIZA', N'Cannot remove: policy {0} in force uses this coverage.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1767, 2, N'ERR_VEHICULO_BAJA_ASEGURADO', N'Cannot remove: vehicle {0} is insured under policy {1}. Remove it from the policy or cancel the policy first.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1768, 2, N'ERR_VEHICULO_PATENTE_FORMATO', N'Invalid plate. Formats: AB123CD or ABC123 (cars), A123BCD or 123ABC (motorcycles).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1769, 2, N'ERR_USUARIO_CONTRASENA_ACTUAL', N'The current password is not correct.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1770, 2, N'ERR_USUARIO_CONTRASENA_IGUAL', N'The new password must be different from the current one.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1771, 2, N'ERR_BACKUP_RUTA_LARGA', N'The path is too long (259 characters maximum including the file name).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1772, 2, N'ERR_BACKUP_FALLO', N'The backup could not be completed: {0}', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1773, 2, N'ERR_BACKUP_CARPETA', N'the folder does not exist or the SQL Server account cannot write to it.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1774, 2, N'ERR_BACKUP_MOTOR', N'the database engine returned error {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1775, 2, N'ERR_ENDOSO_RENOVAR_CANCELADA', N'A cancelled policy cannot be renewed.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1776, 2, N'ERR_ENDOSO_SUSPENDER_NO_VIGENTE', N'Only an active policy can be suspended.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1777, 2, N'ERR_BACKUP_DIRECTORIO', N'A destination folder is required.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1778, 2, N'ERR_BITACORA_DIAS', N'The number of days must be between 1 and {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1779, 2, N'ERR_BACKUP_SOLO_LOCAL', N'The backup can only be saved to a local folder on the server.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1780, 2, N'ERR_BACKUP_INTERVALO', N'The interval must be between 0 and {0} minutes.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1781, 2, N'ERR_DESCUENTO_ESCALONADO_EXTRA', N'A tiered discount requires an extra value greater than 0.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1782, 2, N'ERR_DESCUENTO_ESCALONADO_MINIMO', N'A tiered discount requires a minimum amount greater than 0.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1783, 2, N'ERR_DESCUENTO_ESCALONADO_TOPE', N'Base plus extra percentage cannot exceed 100%.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1784, 2, N'ERR_LOGIN_FALLIDO', N'Incorrect username or password. After {0} failed attempts the account is locked: if you cannot sign in, ask an administrator for help.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1785, 2, N'ERR_SOLO_WEBMASTER', N'Only a webmaster can perform this operation.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1786, 2, N'ERR_BACKUP_INTERVALO_GUARDAR', N'The backup interval could not be saved. Try again or contact the database administrator.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1787, 2, N'BACKUP_MSG_AUTO_EN_CURSO', N'No backup was made at sign-in: another automatic backup is in progress.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1788, 2, N'MANTENIMIENTO_LBL_RECALCULAR_BLOQUEADO', N'The differences affect users or permissions: they cannot be accepted as correct. Restore a backup.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1789, 2, N'MANTENIMIENTO_MSG_RECALCULO_ERROR', N'Not recalculated: some tables could not be read. Try again in a few minutes.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1790, 2, N'MANTENIMIENTO_MSG_RECALCULO_SEGURIDAD', N'Not recalculated: there are differences in users or permissions. Restore a backup.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1791, 2, N'POLIZADETALLE_BTN_DESHACER', N'Undo last endorsement', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1792, 2, N'POLIZADETALLE_CONFIRMAR_DESHACER', N'Undo this policy''s last endorsement? It is recorded as a new version.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1793, 2, N'POLIZADETALLE_MSG_ENDOSO_DESHECHO', N'Endorsement undone: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1794, 2, N'POLIZADETALLE_LBL_REVERTIDO_EL', N'Reverted {0}', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1795, 2, N'ERR_ENDOSO_NADA_PARA_DESHACER', N'There are no endorsements to undo in this session.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1796, 2, N'ERR_ENDOSO_DESHACER_NO_ULTIMO', N'Only the policy''s latest non-reverted endorsement can be undone: it was already reverted or another endorsement was made afterwards.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1797, 2, N'ERR_ENDOSO_DESHACER_CLIENTE_INACTIVO', N'The cancellation cannot be undone: the policyholder has been deactivated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1798, 2, N'ERR_DESCUENTO_VIGENCIA', N'The validity start date cannot be after the end date.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1799, 2, N'ERR_CLIENTE_FECHA_NAC_REQUERIDA', N'Date of birth is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1800, 2, N'ERR_CLIENTE_ZONA_REQUERIDA', N'Select a zone', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1801, 2, N'ERR_FACTOR_CLAVE_RANGO', N'Invalid key "{0}": use a range such as "18-25", a minimum such as "66+" or a single value such as "3".', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1802, 2, N'ERR_FACTOR_RANGO_SUPERPUESTO', N'Range "{0}" overlaps the existing range "{1}".', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1803, 2, N'ERR_FACTOR_CLAVE_ANTECEDENTES', N'Invalid key "{0}": use a number of claims from 0 to {1} or "{2}+".', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1804, 2, N'ERR_FACTOR_CLAVE_HISTORIAL', N'Invalid key "{0}": history only accepts "LIMPIO" or "CON_OBS".', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1805, 2, N'ERR_RESTORE_RUTA', N'A backup path is required.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1806, 2, N'ERR_RESTORE_BACKUP_DESCONOCIDO', N'The file is not a known full backup of this database.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1807, 2, N'ERR_LOGIN_REQUERIDOS', N'Username and password are required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1808, 2, N'ERR_TEXTO_NOMBRE', N'{0} is not valid: {1} to {2} characters, with letters and no special symbols.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1809, 2, N'ERR_TEXTO_LIBRE', N'{0} is not valid: up to {1} characters and no special characters.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1810, 2, N'CAMPO_NOMBRE', N'The name', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1811, 2, N'CAMPO_DESCRIPCION', N'The description', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1812, 2, N'CAMPO_MOTIVO', N'The reason', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1813, 2, N'CAMPO_MARCA', N'The make', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1814, 2, N'CAMPO_MODELO', N'The model', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1815, 2, N'CAMPO_TEXTO', N'The text', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1816, 2, N'ERR_DATOS_PANTALLA', N'The data on the page is not valid. Reload the page.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1817, 2, N'ERR_FACTOR_TIPO', N'Invalid factor type.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1818, 2, N'ERR_FACTOR_CLAVE_FORMATO', N'The key only allows letters, numbers and underscores (2 to 50).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1819, 2, N'ERR_TRADUCCION_MARCADORES', N'The text uses placeholders that this key does not support.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1820, 2, N'ERR_CLIENTE_DIRECCION', N'invalid address (up to 200 characters, with letters or numbers)', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1821, 2, N'ERR_USUARIO_FORMATO', N'The username must have 3 to 50 letters, numbers, dots, hyphens or underscores.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1822, 2, N'ERR_USUARIO_EMAIL', N'Invalid email (up to 150 characters).', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1823, 2, N'ERR_USUARIO_CONTRASENA_MAX', N'The password can have up to 128 characters and cannot contain control characters or emojis.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1824, 2, N'ERR_BACKUP_RUTA_RELATIVA', N'The folder cannot contain "..".', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1825, 2, N'ERROR_MSG_DATOS_GRANDES', N'The data sent is too large: the maximum is 4 MB.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1826, 2, N'ERR_DESCUENTO_CODIGO_FORMATO', N'Invalid code: 3 to 20 letters, numbers or underscores.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1827, 2, N'ERR_DESCUENTO_FECHA_RANGO', N'Validity dates must be from 1900 onwards.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1828, 2, N'ERR_TRADUCCION_MODULO_FORMATO', N'The module only allows letters, numbers and underscores.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1829, 2, N'ERR_SIN_PERMISO', N'You do not have permission to perform this operation.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1830, 2, N'ERR_VEHICULO_INACTIVO', N'The vehicle has been removed. Reload the list.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1831, 2, N'ERR_ENDOSO_MAX_VEHICULOS', N'The policy already has {0} vehicles, the maximum allowed.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1832, 2, N'ERR_CLIENTE_XML_MAXIMO', N'The file has {0} customers; the maximum per import is {1}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1833, 2, N'ERR_LOGIN_NO_DISPONIBLE', N'The system is not available right now. Please try again later.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1834, 2, N'ERR_USUARIO_REQUERIDO', N'Username is required', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1835, 2, N'ERR_USUARIO_EXISTE', N'The username already exists', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1836, 2, N'ERR_USUARIO_NO_EXISTE', N'The user does not exist', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1837, 2, N'ERR_USUARIO_BAJA_PROPIA', N'You cannot deactivate your own user.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1838, 2, N'ERR_USUARIO_SIN_COMPONENTES', N'Assign at least one family or permission.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1839, 2, N'ERR_USUARIO_ULTIMO_WEBMASTER', N'This is the only webmaster: assign the Webmaster family to another user first.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1840, 2, N'ERR_USUARIO_ULTIMO_ADMIN', N'This is the only user who can manage users: assign the permission to someone else first.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1841, 2, N'ERR_USUARIO_SOLO_WEBMASTER_MODIFICA', N'Only a webmaster can modify another webmaster.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1842, 2, N'ERR_USUARIO_SOLO_WEBMASTER_ASIGNA', N'Only a webmaster can assign the Webmaster family or permission.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1843, 2, N'ERR_USUARIO_CONTRASENA_LARGO', N'The password must be at least 8 characters long.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1844, 2, N'ERR_USUARIO_CONTRASENA_POLITICA', N'The password must include an uppercase letter, a lowercase letter, a digit and a special character.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1845, 2, N'ERR_PATENTE_NO_EXISTE', N'The permission does not exist.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1846, 2, N'ERR_PATENTE_NOMBRE_REQUERIDO', N'The name is required.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1847, 2, N'ERR_PATENTE_NOMBRE_LARGO', N'The name must be 3 to 100 characters long.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1848, 2, N'ERR_FAMILIA_NOMBRE_EXISTE', N'A family named {0} already exists.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1849, 2, N'ERR_FAMILIA_NOMBRE_OTRA', N'Another family named {0} already exists.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1850, 2, N'ERR_FAMILIA_NO_EXISTE', N'The family does not exist.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1851, 2, N'ERR_FAMILIA_SOLO_WEBMASTER', N'Only a webmaster can modify families that include the Webmaster permission.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1852, 2, N'ERR_FAMILIA_SISTEMA', N'System families cannot be renamed and their components cannot be removed.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1853, 2, N'ERR_FAMILIA_SE_CONTIENE', N'A family cannot contain itself.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1854, 2, N'ERR_FAMILIA_CICLO', N'{0} cannot be added to {1}: {0} already contains {1}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1855, 2, N'ERR_COMPONENTE_NO_DISPONIBLE', N'Some of the selected components are no longer available.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1856, 2, N'ERR_COMPONENTE_NO_EXISTE', N'The component does not exist.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1857, 2, N'ERR_COMPONENTE_SISTEMA_BAJA', N'System components cannot be deactivated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1858, 2, N'ERR_COMPONENTE_EN_FAMILIAS', N'Before deactivating it, remove it from these families: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1859, 2, N'ERR_COMPONENTE_EN_USUARIOS', N'It is assigned to these users: {0}.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1860, 2, N'ERR_COMPONENTE_DADO_DE_BAJA', N'{0} is deactivated and cannot be assigned.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1861, 2, N'ERR_IDIOMA_CODIGO_EXISTE', N'A language with code {0} already exists.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1862, 2, N'ERR_IDIOMA_CODIGO_OTRO', N'Another language with code {0} already exists.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1863, 2, N'ERR_IDIOMA_NO_EXISTE', N'The language does not exist.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1864, 2, N'ERR_IDIOMA_QUITAR_DEFECTO', N'To remove the default, mark another language as the default.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1865, 2, N'ERR_IDIOMA_DEFECTO_DESACTIVAR', N'The default language cannot be deactivated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1866, 2, N'ERR_IDIOMA_DEFECTO_BAJA', N'The default language cannot be deactivated.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1867, 2, N'ERR_IDIOMA_INACTIVO_DEFECTO', N'An inactive language cannot be the default.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1868, 2, N'ERR_IDIOMA_CODIGO_FORMATO', N'The code must have 2 to 5 letters (a hyphen is allowed), for example es, en or pt-br.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1869, 2, N'ERR_IDIOMA_NOMBRE_LARGO', N'The name must be 2 to 50 characters long.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1870, 2, N'ERR_TRADUCCION_NO_EXISTE', N'The translation does not exist.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1871, 2, N'ERR_TRADUCCION_CLAVE_EXISTE', N'Key {0} already exists in this language.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1872, 2, N'ERR_TRADUCCION_CLAVE_FORMATO', N'The key must be 2 to 100 characters long: letters, digits, hyphens or underscores.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1873, 2, N'ERR_TRADUCCION_TEXTO_LARGO', N'The text must be 1 to 500 characters long.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1874, 2, N'ERR_TRADUCCION_TEXTO_MENOR', N'The text cannot contain the < character.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1875, 2, N'ERR_TRADUCCION_MODULO_LARGO', N'The module cannot exceed 50 characters.', N'ERRORES', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1876, 2, N'ENDOSO_MOTIVO_EMISION', N'Issuance', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1877, 2, N'ENDOSO_MOTIVO_REVERSION', N'Reversal of: {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1878, 2, N'ENDOSO_MOTIVO_REVERSION_ALTA', N'Reversal of vehicle addition endorsement', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1879, 2, N'ENDOSO_DESC_ACTIVAR', N'Activate policy', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1880, 2, N'ENDOSO_DESC_SUSPENDER', N'Suspend policy', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1881, 2, N'ENDOSO_DESC_SUSPENDER_MOTIVO', N'Suspend policy: {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1882, 2, N'ENDOSO_DESC_CANCELAR', N'Cancel policy', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1883, 2, N'ENDOSO_DESC_CANCELAR_MOTIVO', N'Cancel policy: {0}', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1884, 2, N'ENDOSO_DESC_RENOVAR', N'Renew policy for {0} months', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1885, 2, N'ENDOSO_DESC_CAMBIAR_COBERTURA', N'Change coverage to #{0}', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1886, 2, N'ENDOSO_DESC_ALTA_VEHICULO', N'Add vehicle #{0} to fleet', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1887, 2, N'ENDOSO_DESC_BAJA_VEHICULO', N'Remove vehicle #{0} from fleet', N'ENDOSOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1888, 2, N'ESTADOPOLIZA_VIGENTE', N'Active', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1889, 2, N'ESTADOPOLIZA_ANULADA', N'Voided', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1890, 2, N'ESTADOPOLIZA_VENCIDA', N'Expired', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1891, 2, N'ESTADOPOLIZA_SUSPENDIDA', N'Suspended', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1892, 2, N'ESTADOPOLIZA_CANCELADA', N'Cancelled', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1893, 2, N'ESTADOPOLIZA_RENOVADA', N'Renewed', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1894, 2, N'TIPOENDOSO_ACTIVAR', N'Activation', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1895, 2, N'TIPOENDOSO_SUSPENDER', N'Suspension', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1896, 2, N'TIPOENDOSO_CANCELAR', N'Cancellation', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1897, 2, N'TIPOENDOSO_RENOVAR', N'Renewal', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1898, 2, N'TIPOENDOSO_CAMBIARCOBERTURA', N'Coverage change', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1899, 2, N'TIPOENDOSO_ALTAVEHICULO', N'Vehicle added', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1900, 2, N'TIPOENDOSO_BAJAVEHICULO', N'Vehicle removed', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1901, 2, N'TIPOEVENTOBITACORA_LOGINOK', N'Sign-in', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1902, 2, N'TIPOEVENTOBITACORA_LOGINFAIL', N'Failed sign-in', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1903, 2, N'TIPOEVENTOBITACORA_LOGOUT', N'Sign-out', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1904, 2, N'TIPOEVENTOBITACORA_ALTA', N'Creation', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1905, 2, N'TIPOEVENTOBITACORA_MODIFICACION', N'Update', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1906, 2, N'TIPOEVENTOBITACORA_BAJA', N'Deactivation', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1907, 2, N'TIPOEVENTOBITACORA_EMISION', N'Issuance', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1908, 2, N'TIPOEVENTOBITACORA_ENDOSO', N'Endorsement', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1909, 2, N'TIPOEVENTOBITACORA_CAMBIOPERMISO', N'Permission change', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1910, 2, N'TIPOEVENTOBITACORA_SISTEMA', N'System', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1911, 2, N'SEVERIDADBITACORA_INFO', N'Info', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1912, 2, N'SEVERIDADBITACORA_WARNING', N'Warning', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1913, 2, N'SEVERIDADBITACORA_ERROR', N'Error', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1914, 2, N'SEVERIDADBITACORA_CRITICAL', N'Critical', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1915, 2, N'FORMAPAGO_CONTADO', N'Single payment', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1916, 2, N'FORMAPAGO_MENSUAL', N'Monthly', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1917, 2, N'FORMAPAGO_TRIMESTRAL', N'Quarterly', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1918, 2, N'FORMAPAGO_SEMESTRAL', N'Semiannual', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1919, 2, N'FORMAPAGO_ANUAL', N'Annual', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1920, 2, N'TIPOVEHICULO_SEDAN', N'Sedan', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1921, 2, N'TIPOVEHICULO_FAMILIAR', N'Family car', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1922, 2, N'TIPOVEHICULO_SUV', N'SUV', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1923, 2, N'TIPOVEHICULO_CAMIONETA', N'Pickup truck', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1924, 2, N'TIPOVEHICULO_COMERCIAL', N'Commercial', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1925, 2, N'TIPOVEHICULO_DEPORTIVO', N'Sports car', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1926, 2, N'TIPOVEHICULO_COUPE', N'Coupe', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1927, 2, N'TIPOVEHICULO_PREMIUM', N'Premium', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1928, 2, N'TIPOVEHICULO_LUJO', N'Luxury', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1929, 2, N'TIPOVEHICULO_MOTO', N'Motorcycle', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1930, 2, N'TIPOSEGURO_AUTO_PARTICULAR', N'Private car', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1931, 2, N'TIPOSEGURO_AUTO_COMERCIAL', N'Commercial vehicle', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1932, 2, N'TIPOSEGURO_MOTO', N'Motorcycle', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1933, 2, N'BACKUP_TIPO_D', N'Full', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1934, 2, N'BACKUP_TIPO_I', N'Differential', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1935, 2, N'BACKUP_TIPO_L', N'Log', N'CATALOGOS', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1936, 2, N'PDF_TITULO_DOC', N'Policy {0}', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1937, 2, N'PDF_TITULO', N'INSURANCE POLICY', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1938, 2, N'PDF_ENCABEZADO', N'InsurMaster — Digital insurance product management system', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1939, 2, N'PDF_LBL_NUMERO', N'Policy number:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1940, 2, N'PDF_LBL_ESTADO', N'Status:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1941, 2, N'PDF_LBL_FECHA_EMISION', N'Issue date:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1942, 2, N'PDF_LBL_VIGENCIA', N'Term:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1943, 2, N'PDF_LBL_FORMA_PAGO', N'Payment method:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1944, 2, N'PDF_SEC_ASEGURADO', N'POLICYHOLDER', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1945, 2, N'PDF_LBL_NOMBRE', N'Name:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1946, 2, N'PDF_LBL_DNI', N'ID number:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1947, 2, N'PDF_LBL_EMAIL', N'Email:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1948, 2, N'PDF_LBL_TELEFONO', N'Phone:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1949, 2, N'PDF_LBL_DIRECCION', N'Address:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1950, 2, N'PDF_SEC_PRODUCTO', N'PRODUCT AND COVERAGE', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1951, 2, N'PDF_LBL_PRODUCTO', N'Product:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1952, 2, N'PDF_LBL_TIPO', N'Type:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1953, 2, N'PDF_LBL_COBERTURA', N'Coverage:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1954, 2, N'PDF_LBL_CATEGORIA', N'Category:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1955, 2, N'PDF_LBL_SUMA', N'Sum insured:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1956, 2, N'PDF_LBL_FRANQUICIA', N'Deductible:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1957, 2, N'PDF_SEC_VEHICULOS_FLOTA', N'INSURED VEHICLES (FLEET)', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1958, 2, N'PDF_SEC_VEHICULO', N'INSURED VEHICLE', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1959, 2, N'PDF_COL_PATENTE', N'Plate', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1960, 2, N'PDF_COL_MARCA_MODELO', N'Make / Model', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1961, 2, N'PDF_COL_ANIO', N'Year', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1962, 2, N'PDF_COL_TIPO', N'Type', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1963, 2, N'PDF_COL_PRIMA', N'Premium', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1964, 2, N'PDF_LBL_BAJA', N'(REMOVED)', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1965, 2, N'PDF_SEC_TOTAL', N'TOTAL', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1966, 2, N'PDF_LBL_PRIMA_TOTAL', N'Total premium:', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1967, 2, N'PDF_PIE', N'Document generated on {0} - Policy {1}', N'PDF', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1968, 2, N'INTEGRIDAD_TODA_LA_TABLA', N'{0} (entire table)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1969, 2, N'INTEGRIDAD_DVH_FALTANTE', N'The row check digit is missing (possible tampering)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1970, 2, N'INTEGRIDAD_DVH_DISTINTO', N'Row modified outside the application', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1971, 2, N'INTEGRIDAD_DVV_FALTANTE', N'The table check value is missing (possible deletion)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1972, 2, N'INTEGRIDAD_DVV_DISTINTO', N'The table check value does not match', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1973, 2, N'INTEGRIDAD_INCONSISTENCIA', N'Integrity inconsistency', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1974, 2, N'INTEGRIDAD_NO_VERIFICADA', N'The table could not be verified (read error)', N'INTEGRIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1975, 2, N'FAMILIA_OPERADOR', N'Operator', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1976, 2, N'FAMILIA_SUPERVISOR', N'Supervisor', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1977, 2, N'FAMILIA_ADMINISTRADOR', N'Administrator', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1978, 2, N'FAMILIA_WEBMASTER', N'Webmaster', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1979, 2, N'PATENTE_ABM_CLIENTE', N'Customer management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1980, 2, N'PATENTE_ABM_VEHICULO', N'Vehicle management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1981, 2, N'PATENTE_COTIZAR', N'Create quotes', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1982, 2, N'PATENTE_EMITIR_POLIZA', N'Issue policies', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1983, 2, N'PATENTE_ENDOSAR_POLIZA', N'Endorse policies', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1984, 2, N'PATENTE_ABM_COBERTURA', N'Coverage type management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1985, 2, N'PATENTE_ABM_FACTOR', N'Risk factor management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1986, 2, N'PATENTE_ABM_PRODUCTO', N'Product management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1987, 2, N'PATENTE_ABM_DESCUENTO', N'Discount management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1988, 2, N'PATENTE_ABM_USUARIO', N'User management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1989, 2, N'PATENTE_ABM_FAMILIA', N'Family management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1990, 2, N'PATENTE_ABM_PATENTE', N'Permission management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1991, 2, N'PATENTE_ABM_IDIOMA', N'Language management', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1992, 2, N'PATENTE_VER_BITACORA', N'View system log', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1993, 2, N'PATENTE_WEBMASTER', N'Emergency access (integrity check bypass)', N'SEGURIDAD', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1994, 2, N'BITACORA_MOD_AUTH', N'Authentication', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1995, 2, N'BITACORA_MOD_BACKUP', N'Backup', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1996, 2, N'BITACORA_MOD_BITACORA', N'Audit log', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1997, 2, N'BITACORA_MOD_CLIENTE', N'Customer', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1998, 2, N'BITACORA_MOD_COTIZACION', N'Quote', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (1999, 2, N'BITACORA_MOD_DESCUENTO', N'Discount', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2000, 2, N'BITACORA_MOD_ERROR', N'Error', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora));
    INSERT INTO Traduccion (Id, IdiomaId, Clave, Texto, Modulo, FechaCreacion) VALUES
        (2001, 2, N'BITACORA_MOD_FACTORRIESGO', N'Risk factor', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2002, 2, N'BITACORA_MOD_FAMILIA', N'Family', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2003, 2, N'BITACORA_MOD_IDIOMA', N'Language', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2004, 2, N'BITACORA_MOD_INTEGRIDAD', N'Integrity', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2005, 2, N'BITACORA_MOD_PATENTE', N'Permission', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2006, 2, N'BITACORA_MOD_POLIZA', N'Policy', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2007, 2, N'BITACORA_MOD_PRODUCTO', N'Product', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2008, 2, N'BITACORA_MOD_RESTORE', N'Restore', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2009, 2, N'BITACORA_MOD_TIPOCOBERTURA', N'Coverage type', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2010, 2, N'BITACORA_MOD_TRADUCCION', N'Translation', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2011, 2, N'BITACORA_MOD_USUARIO', N'User', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2012, 2, N'BITACORA_MOD_VEHICULO', N'Vehicle', N'BITACORA', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2013, 2, N'DATOENDOSO_NUMEROPOLIZA', N'Policy number', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2014, 2, N'DATOENDOSO_PRIMA', N'Premium', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2015, 2, N'DATOENDOSO_ESTADO', N'Status', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2016, 2, N'DATOENDOSO_VEHICULOID', N'Vehicle', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2017, 2, N'DATOENDOSO_PRIMAAGREGADA', N'Added premium', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2018, 2, N'DATOENDOSO_PRIMATOTAL', N'Total premium', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2019, 2, N'DATOENDOSO_POLIZAVEHICULOID', N'Policy vehicle', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2020, 2, N'DATOENDOSO_PRIMAVEHICULO', N'Vehicle premium', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2021, 2, N'DATOENDOSO_COBERTURAID', N'Coverage', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora)),
        (2022, 2, N'DATOENDOSO_FECHAFIN', N'End date', N'POLIZADETALLE', DATEADD(MILLISECOND, -60510, @Ahora));
    SET IDENTITY_INSERT Traduccion OFF;

    -- Configuracion (10)
    INSERT INTO Configuracion (Clave, Valor, FechaModificacion) VALUES
        (N'DvvTablasVacias', N'1', DATEADD(MILLISECOND, -63487, @Ahora)),
        (N'FormatoDVHPoliza', N'2', DATEADD(MILLISECOND, -63426, @Ahora)),
        -- Umbrales de actividad sospechosa (RF-03, DetectorActividadSospechosa)
        (N'SEGURIDAD_IP_FALLOS', N'10', DATEADD(MILLISECOND, -60500, @Ahora)),
        (N'SEGURIDAD_IP_USUARIOS', N'3', DATEADD(MILLISECOND, -60500, @Ahora)),
        (N'SEGURIDAD_IP_VENTANA_MINUTOS', N'5', DATEADD(MILLISECOND, -60500, @Ahora)),
        (N'SEGURIDAD_IP_BLOQUEO_MINUTOS', N'15', DATEADD(MILLISECOND, -60500, @Ahora)),
        -- Vencimiento del link de recuperacion de contrasena (RF-07, BO_RecuperacionClave)
        (N'RECUPERACION_MINUTOS', N'30', DATEADD(MILLISECOND, -60500, @Ahora)),
        -- Tiempo de sesion e intentos antes del bloqueo (RF-09, BO_Configuracion)
        (N'SESION_MINUTOS', N'20', DATEADD(MILLISECOND, -60500, @Ahora)),
        (N'LOGIN_INTENTOS_BLOQUEO', N'3', DATEADD(MILLISECOND, -60500, @Ahora)),
        -- Anios de siniestros que cuentan en el factor de antecedentes (M-01, BO_Siniestro)
        (N'SINIESTROS_ANIOS', N'5', DATEADD(MILLISECOND, -60500, @Ahora)),
        -- Dias de mora antes de suspender la poliza (M-04, BO_Cuota)
        (N'MORA_DIAS', N'30', DATEADD(MILLISECOND, -60500, @Ahora)),
        -- Alertas por correo ante incidencias criticas (M-03, AlertaIncidencia): 1 si, 0 no
        (N'ALERTAS_CORREO', N'1', DATEADD(MILLISECOND, -60500, @Ahora));

    CLOSE SYMMETRIC KEY ClaveInsurMaster;

    -- ---- DVH de las tablas con formula propia (VerificadorIntegridad.CalcularDVH) ----
    UPDATE Usuario SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', NombreUsuario, '|', dbo.tmp_Desc(Email), '|', PasswordHash, '|',
        dbo.tmp_Bit(Bloqueado), '|', dbo.tmp_Bit(Activo), '|',
        CASE WHEN BloqueoManual = 1 THEN N'BloqueoManual|' ELSE N'' END,
        CASE WHEN DebeCambiarClave = 1 THEN N'CambioClave|' ELSE N'' END));
    UPDATE Componente SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', Nombre, '|', TipoComponente, '|', Codigo, '|',
        dbo.tmp_Bit(EsSistema), '|', dbo.tmp_Bit(Activo), '|'));
    UPDATE FamiliaHijo SET DVH = dbo.tmp_Sha(CONCAT(FamiliaId, '|', HijoId, '|'));
    UPDATE UsuarioComponente SET DVH = dbo.tmp_Sha(CONCAT(UsuarioId, '|', ComponenteId, '|'));
    UPDATE Cliente SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', dbo.tmp_Desc(Dni), '|', dbo.tmp_Desc(Nombre), '|', dbo.tmp_Desc(Apellido), '|',
        CONVERT(CHAR(8), FechaNacimiento, 112), '|', dbo.tmp_Bit(AntecedentesNegativos), '|',
        dbo.tmp_Bit(Activo), '|', dbo.tmp_Desc(Email), '|', dbo.tmp_Desc(Telefono), '|', dbo.tmp_Desc(Direccion), '|',
        dbo.tmp_Desc(CodigoPostal), '|', dbo.tmp_Bit(Validado), '|', dbo.tmp_Bit(RequiereAprobacionEspecial), '|'));
    UPDATE Vehiculo SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', ClienteId, '|', Patente, '|', Marca, '|', Modelo, '|', AnioFabricacion, '|',
        dbo.tmp_Desc(NumeroMotor), '|', dbo.tmp_Desc(NumeroChasis), '|', TipoVehiculo, '|', dbo.tmp_Dec(ValorMercado), '|',
        dbo.tmp_Dec(ValorAsegurado), '|', dbo.tmp_Bit(Validado), '|', dbo.tmp_Bit(Activo), '|'));
    UPDATE Cotizacion SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', NumeroCotizacion, '|', ClienteId, '|', ProductoId, '|', TipoCoberturaId, '|',
        VigenciaMeses, '|', CONVERT(CHAR(8), VigenteHasta, 112), '|', dbo.tmp_Dec(PrimaBase), '|', dbo.tmp_Dec(FactorClienteTotal), '|',
        dbo.tmp_Dec(MontoDescuentos), '|', dbo.tmp_Dec(PrimaFinal), '|', Estado, '|', dbo.tmp_Bit(Activo), '|'));
    UPDATE Poliza SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', NumeroPoliza, '|', CotizacionId, '|', ClienteId, '|', ProductoId, '|',
        TipoCoberturaId, '|', CONVERT(CHAR(8), FechaInicio, 112), '|', CONVERT(CHAR(8), FechaFin, 112), '|', dbo.tmp_Dec(Prima), '|',
        Estado, '|', FormaPago, '|', EstadoPago, '|', dbo.tmp_Bit(Activo), '|', FORMAT(FechaActivacion, 'yyyyMMddHHmmss', 'en-US'), '|',
        FORMAT(FechaSuspension, 'yyyyMMddHHmmss', 'en-US'), '|', FORMAT(FechaCancelacion, 'yyyyMMddHHmmss', 'en-US'), '|',
        dbo.tmp_Desc(MotivoCancelacion), '|'));
    UPDATE PolizaVersion SET DVH = dbo.tmp_Sha(CONCAT(Id, '|', PolizaId, '|', NumeroRevision, '|',
        CASE TipoEndoso WHEN 'Activar' THEN 1 WHEN 'Suspender' THEN 2 WHEN 'Cancelar' THEN 3 WHEN 'Renovar' THEN 4
                        WHEN 'CambiarCobertura' THEN 5 WHEN 'AltaVehiculo' THEN 6 WHEN 'BajaVehiculo' THEN 7 END, '|',
        CONVERT(CHAR(8), FechaVigencia, 112), '|', TipoCoberturaId, '|', dbo.tmp_Dec(Prima), '|', dbo.tmp_Dec(PrimaAjuste), '|',
        Estado, '|', CONVERT(CHAR(8), FechaInicio, 112), '|', CONVERT(CHAR(8), FechaFin, 112), '|', NumeroEndoso, '|', EndosoId, '|',
        SnapshotVehiculos, '|', dbo.tmp_Desc(Motivo), '|', EmitidoPor, '|'));

    -- ---- DVH generico (DigitoVerificadorFila.Calcular) y DVV de todas las tablas ----
    DECLARE @Tabla SYSNAME, @Generica BIT, @Orden NVARCHAR(100), @Sql NVARCHAR(MAX), @Dvv NVARCHAR(100);
    DECLARE tablas CURSOR LOCAL STATIC FOR SELECT * FROM (VALUES
        ('Usuario', 0, 'Id'), ('Componente', 0, 'Id'), ('FamiliaHijo', 0, 'FamiliaId, HijoId'),
        ('UsuarioComponente', 0, 'UsuarioId, ComponenteId'), ('Cliente', 0, 'Id'), ('Vehiculo', 0, 'Id'),
        ('Cotizacion', 0, 'Id'), ('Poliza', 0, 'Id'), ('PolizaVersion', 0, 'Id'),
        ('Producto', 1, 'Id'), ('TipoCobertura', 1, 'Id'), ('FactorRiesgo', 1, 'Id'), ('Descuento', 1, 'Id'),
        ('CotizacionVehiculo', 1, 'Id'), ('CotizacionDescuento', 1, 'Id'), ('FactorRiesgoCliente', 1, 'Id'),
        ('PolizaVehiculo', 1, 'Id'), ('EndosoPoliza', 1, 'Id'), ('EventoBitacora', 1, 'Id'),
        ('Idioma', 1, 'Id'), ('Traduccion', 1, 'Id'), ('IntentoLogin', 1, 'Id'), ('BloqueoIp', 1, 'Id'),
        ('ChatbotRespuesta', 1, 'Id'), ('Incidencia', 1, 'Id'), ('IncidenciaHistorial', 1, 'Id'),
        ('RecuperacionClave', 1, 'Id'), ('Configuracion', 1, 'Id'), ('SesionActiva', 1, 'Id'),
        ('UsuarioDobleFactor', 1, 'Id'), ('CodigoRecuperacion', 1, 'Id'),
        ('Siniestro', 1, 'Id'), ('SiniestroHistorial', 1, 'Id'),
        ('Cuota', 1, 'Id'),
        ('AuditoriaCambio', 1, 'Id')) AS t(Tabla, Generica, Orden);
    OPEN tablas;
    FETCH NEXT FROM tablas INTO @Tabla, @Generica, @Orden;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF @Generica = 1
        BEGIN
            SELECT @Sql = N'UPDATE ' + @Tabla + N' SET DVH = dbo.tmp_Sha(CONCAT(' + STRING_AGG(CONVERT(NVARCHAR(MAX),
                CASE WHEN ty.name = 'varbinary' THEN N'dbo.tmp_Base64(' + c.name + N')'
                     WHEN ty.name = 'decimal' THEN N'dbo.tmp_Dec(' + c.name + N')'
                     WHEN ty.name IN ('date', 'datetime', 'datetime2') THEN N'FORMAT(' + c.name + N', ''yyyyMMddHHmmssfff'', ''en-US'')'
                     WHEN ty.name = 'bit' THEN N'CONVERT(CHAR(1), ' + c.name + N')'
                     ELSE c.name END), N', ''|'', ') WITHIN GROUP (ORDER BY c.column_id) + N', ''|''))'
            FROM sys.columns c JOIN sys.types ty ON ty.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(@Tabla) AND c.name <> 'DVH';
            EXEC (@Sql);
            SET @Sql = N'DECLARE @h NVARCHAR(64) = N'''', @d NVARCHAR(64);
                DECLARE filas CURSOR LOCAL FAST_FORWARD FOR SELECT DVH FROM ' + @Tabla + N' ORDER BY Id;
                OPEN filas; FETCH NEXT FROM filas INTO @d;
                WHILE @@FETCH_STATUS = 0 BEGIN SET @h = dbo.tmp_Sha(@h + @d); FETCH NEXT FROM filas INTO @d; END
                SET @Dvv = N''v2:'' + @h;';
        END
        ELSE
            SET @Sql = N'SELECT @Dvv = dbo.tmp_Sha(STRING_AGG(CONVERT(NVARCHAR(MAX), DVH), N'''') WITHIN GROUP (ORDER BY '
                     + @Orden + N')) FROM ' + @Tabla + N';';
        EXEC sp_executesql @Sql, N'@Dvv NVARCHAR(100) OUTPUT', @Dvv = @Dvv OUTPUT;
        INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (@Tabla, @Dvv);
        FETCH NEXT FROM tablas INTO @Tabla, @Generica, @Orden;
    END
    CLOSE tablas;
    DEALLOCATE tablas;

    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    DECLARE @Fallo NVARCHAR(2000) = CONCAT(ERROR_MESSAGE(), ' (linea ', ERROR_LINE(), ' del bloque de datos)');
    RAISERROR('No se cargaron los datos: %s', 16, 1, @Fallo);
END CATCH
GO

DROP FUNCTION IF EXISTS dbo.tmp_Sha, dbo.tmp_Base64, dbo.tmp_Dec, dbo.tmp_Bit, dbo.tmp_Desc;
GO

-- =============================================================================
-- RESULTADO
-- =============================================================================
IF (SELECT COUNT(*) FROM DigitoVerificador) = 35
BEGIN
    DECLARE @Resumen NVARCHAR(1000), @Maestra NVARCHAR(100) = (SELECT Valor FROM #ClaveMaestra);
    SELECT @Resumen = CONCAT('LISTO. Usuarios: ', (SELECT COUNT(*) FROM Usuario), ', clientes: ', (SELECT COUNT(*) FROM Cliente),
        ', vehiculos: ', (SELECT COUNT(*) FROM Vehiculo), ', cotizaciones: ', (SELECT COUNT(*) FROM Cotizacion),
        ', polizas: ', (SELECT COUNT(*) FROM Poliza), ', traducciones: ', (SELECT COUNT(*) FROM Traduccion), '.');
    PRINT @Resumen;
    PRINT 'Ya se puede ejecutar la aplicacion.';
    PRINT 'Contrasena de la master key (solo hace falta para restaurar esta base en OTRA instancia): ' + @Maestra;
END
ELSE
    RAISERROR('La base quedo incompleta: revisar los errores de arriba y volver a correr el script.', 16, 1);
DROP TABLE IF EXISTS #ClaveMaestra;
GO
SET NOEXEC OFF;
GO
