/*
================================================================================
  CotizadorSeguros - SCRIPT MASTER (levanta todo con un solo .sql)
================================================================================
  Que hace, en orden:
    [1/3] Crea la base CotizadorSeguros desde cero (CotizadorSeguros_DDL.sql):
          36 tablas con PK, FK, CHECK e indices; DVH en todas las tablas; tabla
          DigitoVerificador; Idioma y Traduccion; cifrado de columnas (master key
          + certificado CertInsurMaster + clave AES-256 ClaveInsurMaster);
          funcion dbo.fn_HashDni; vistas VW_ClienteCompleto y VW_PolizaActiva.
    [2/3] Crea el usuario propio de la app, insurmaster_app (007), con permisos
          minimos: db_owner de la base, dbcreator (restore) y lectura del
          historial de backups en msdb. No es sysadmin.
    [3/3] OPCIONAL: pasa la base a RECOVERY FULL y crea los 3 jobs de backup
          del SQL Server Agent (003): FULL domingos 02:00, DIFF lunes a sabado
          02:00 y LOG cada 4 horas, en C:\Backups\CotizadorSeguros.
          Necesita SQL Server Agent (no existe en SQL Server Express / LocalDB).

  Los scripts 004 (en database/legacy), 005 y 006 NO se incluyen: son migraciones para bases viejas y
  el DDL consolidado ya trae todo lo que agregan (EsSistema, DVH, Idioma/Traduccion,
  cifrado en el motor, DniHash).

  DATOS: este script deja la base vacia. Usuarios, familias y patentes,
  catalogos, transacciones de ejemplo e idiomas los carga la app en el primer
  arranque (DatosSemilla.Inicializar), porque hashea las contrasenas con PBKDF2,
  cifra con la clave del motor y calcula los digitos verificadores.

  !! ATENCION: si la base CotizadorSeguros ya existe, SE BORRA y se recrea.

  COMO CORRERLO
    a) SSMS: menu Query > SQLCMD Mode (tiene que quedar activado), completar las
       variables de abajo y ejecutar (F5) conectado a la instancia.
    b) Linea de comandos (las -v pisan a las :setvar solo si se borran las de abajo):
         sqlcmd -S <servidor> -E -I -i CotizadorSeguros_MASTER.sql
       (-E = autenticacion de Windows; con usuario: -U sa -P "<contrasena>")

  Correrlo con un administrador de la instancia (sa o sysadmin).
================================================================================
*/

-- =============================================================================
-- VARIABLES (completar antes de ejecutar)
-- =============================================================================
-- Contrasena de la Database Master Key. Guardarla: hace falta para restaurar la
-- base en OTRA instancia.
:setvar DMK_PASSWORD "CAMBIAR_ClaveMaster_2026!"
-- Contrasena del login insurmaster_app (la que va en la variable INSURMASTER_DB).
:setvar APP_PASSWORD "CAMBIAR_ClaveApp_2026!"
-- 1 = crear el usuario insurmaster_app / 0 = no (la app usa seguridad integrada).
:setvar CREAR_USUARIO_APP "1"
-- 1 = crear los jobs de backup (requiere SQL Server Agent) / 0 = no.
:setvar CREAR_JOBS_BACKUP "0"

:on error exit

SET NOCOUNT ON;
SET XACT_ABORT ON;
-- sqlcmd arranca con QUOTED_IDENTIFIER OFF y los indices filtrados lo necesitan en ON.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Corta antes de tocar nada si quedaron las contrasenas de ejemplo.
IF '$(DMK_PASSWORD)' LIKE 'CAMBIAR%'
   OR ('$(CREAR_USUARIO_APP)' = '1' AND '$(APP_PASSWORD)' LIKE 'CAMBIAR%')
    RAISERROR('Completar DMK_PASSWORD y APP_PASSWORD en la seccion VARIABLES antes de ejecutar.', 16, 1);
GO

-- =============================================================================
-- [1/3] ESQUEMA (CotizadorSeguros_DDL.sql)
-- =============================================================================
USE master;
GO

IF DB_ID('CotizadorSeguros') IS NOT NULL
BEGIN
    ALTER DATABASE CotizadorSeguros SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CotizadorSeguros;
END
GO

CREATE DATABASE CotizadorSeguros;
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
-- SERVICE MASTER KEY). No esta escrito aca: se pasa al correr el script
--   sqlcmd -S <servidor> -I -v DMK_PASSWORD="<contrasena>" -i CotizadorSeguros_DDL.sql
-- y se guarda en un gestor de contrasenas.
-- ============================================================================
CREATE MASTER KEY ENCRYPTION BY PASSWORD = '$(DMK_PASSWORD)';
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
    CONSTRAINT FK_EndosoPoliza_Usuario  FOREIGN KEY (EmitidoPor)  REFERENCES Usuario(Id),
    -- El nombre del enum TipoEndoso (Entity/Enumeraciones.cs). Lo mismo que el 008.
    CONSTRAINT CK_EndosoPoliza_TipoEndoso CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'))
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
    CONSTRAINT FK_PolizaVersion_Usuario       FOREIGN KEY (EmitidoPor)      REFERENCES Usuario(Id),
    CONSTRAINT CK_PolizaVersion_TipoEndoso CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'))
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

PRINT '[1/3] Esquema creado: 36 tablas, claves de cifrado, funciones fn_HashDni y fn_HashIp y vistas.';
GO


-- =============================================================================
-- [2/3] USUARIO DE LA APP (007_usuario_app_y_claves.sql)
-- =============================================================================
-- La master key se acaba de crear con DMK_PASSWORD, asi que no hace falta el
-- REGENERATE del 007; ALLOW_SNAPSHOT_ISOLATION ya lo activo el paso 1.
USE master;
GO
IF '$(CREAR_USUARIO_APP)' = '1'
BEGIN
    IF SUSER_ID('insurmaster_app') IS NULL
        CREATE LOGIN insurmaster_app WITH PASSWORD = '$(APP_PASSWORD)',
            CHECK_POLICY = ON, DEFAULT_DATABASE = CotizadorSeguros;
    ELSE
        ALTER LOGIN insurmaster_app WITH PASSWORD = '$(APP_PASSWORD)';
    ALTER SERVER ROLE dbcreator ADD MEMBER insurmaster_app;
END
GO

USE CotizadorSeguros;
GO
IF '$(CREAR_USUARIO_APP)' = '1'
BEGIN
    IF USER_ID('insurmaster_app') IS NULL
        CREATE USER insurmaster_app FOR LOGIN insurmaster_app;
    ALTER ROLE db_owner ADD MEMBER insurmaster_app;
END
GO

USE msdb;
GO
IF '$(CREAR_USUARIO_APP)' = '1'
BEGIN
    IF USER_ID('insurmaster_app') IS NULL
        CREATE USER insurmaster_app FOR LOGIN insurmaster_app;
    GRANT SELECT ON dbo.backupset TO insurmaster_app;
    GRANT SELECT ON dbo.backupmediafamily TO insurmaster_app;
    PRINT '[2/3] Usuario insurmaster_app creado (db_owner + dbcreator + lectura de historial de backups).';
END
ELSE
    PRINT '[2/3] Usuario de la app: omitido (CREAR_USUARIO_APP = 0).';
GO

-- =============================================================================
-- [3/3] BACKUPS (003_backup_jobs.sql) - opcional
-- =============================================================================
USE master;
GO
IF '$(CREAR_JOBS_BACKUP)' = '1'
BEGIN
    -- Los log backups necesitan RECOVERY FULL.
    ALTER DATABASE CotizadorSeguros SET RECOVERY FULL;
    -- Carpeta de destino (si ya existe no hace nada).
    EXEC master.dbo.xp_create_subdir N'C:\Backups\CotizadorSeguros';
END
GO

USE msdb;
GO

-- =============================================================================
-- 1. Job FULL - domingos 02:00, retencion 4 semanas (28 dias)
-- =============================================================================
IF '$(CREAR_JOBS_BACKUP)' = '1'
BEGIN
    IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup FULL')
        EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup FULL';

    EXEC msdb.dbo.sp_add_job
        @job_name = N'CotizadorSeguros - Backup FULL',
        @description = N'Backup FULL semanal de CotizadorSeguros. Retencion 28 dias.',
        @enabled = 1,
        @notify_level_eventlog = 2;   -- log on failure

    EXEC msdb.dbo.sp_add_jobstep
        @job_name = N'CotizadorSeguros - Backup FULL',
        @step_name = N'Backup FULL',
        @subsystem = N'TSQL',
        @database_name = N'master',
        @command = N'
    DECLARE @File NVARCHAR(260) =
        N''C:\Backups\CotizadorSeguros\FULL_'' +
        CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
        REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
        N''.bak'';

    -- La aplicacion la lee antes de restaurar (rechaza los anteriores al script 016).
    DECLARE @Esquema NVARCHAR(50) =
        CASE WHEN OBJECT_ID(N''CotizadorSeguros.dbo.AuditoriaCambio'') IS NOT NULL THEN N''Esquema 016''
             WHEN OBJECT_ID(N''CotizadorSeguros.dbo.Cuota'') IS NOT NULL THEN N''Esquema 015''
             WHEN OBJECT_ID(N''CotizadorSeguros.dbo.Siniestro'') IS NOT NULL THEN N''Esquema 014'' ELSE N''Esquema 013'' END;

    BACKUP DATABASE [CotizadorSeguros]
        TO DISK = @File
        WITH INIT, COMPRESSION, CHECKSUM,
             NAME = N''CotizadorSeguros - Full'', DESCRIPTION = @Esquema,
             STATS = 10;

    -- Purga: borrar los .bak de mas de 28 dias
    DECLARE @Limite NVARCHAR(19) = CONVERT(NVARCHAR(19), DATEADD(DAY, -28, GETDATE()), 126);
    EXEC master.sys.xp_delete_file 0,
         N''C:\Backups\CotizadorSeguros\'',
         N''bak'',
         @Limite,
         1;
    ',
        @retry_attempts = 1,
        @retry_interval = 5;

    EXEC msdb.dbo.sp_add_schedule
        @schedule_name = N'CotizadorSeguros - Domingos 02:00',
        @freq_type = 8,           -- weekly
        @freq_interval = 1,       -- Sunday (1=Sun)
        @freq_recurrence_factor = 1,
        @active_start_time = 020000;

    EXEC msdb.dbo.sp_attach_schedule
        @job_name = N'CotizadorSeguros - Backup FULL',
        @schedule_name = N'CotizadorSeguros - Domingos 02:00';

    EXEC msdb.dbo.sp_add_jobserver
        @job_name = N'CotizadorSeguros - Backup FULL';
END
GO

-- =============================================================================
-- 2. Job DIFFERENTIAL - lunes a sabado 02:00, retencion 7 dias
-- =============================================================================
IF '$(CREAR_JOBS_BACKUP)' = '1'
BEGIN
    IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup DIFF')
        EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup DIFF';

    EXEC msdb.dbo.sp_add_job
        @job_name = N'CotizadorSeguros - Backup DIFF',
        @description = N'Backup diferencial diario (L a S) de CotizadorSeguros. Retencion 7 dias.',
        @enabled = 1,
        @notify_level_eventlog = 2;

    EXEC msdb.dbo.sp_add_jobstep
        @job_name = N'CotizadorSeguros - Backup DIFF',
        @step_name = N'Backup DIFF',
        @subsystem = N'TSQL',
        @database_name = N'master',
        @command = N'
    DECLARE @File NVARCHAR(260) =
        N''C:\Backups\CotizadorSeguros\DIFF_'' +
        CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
        REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
        N''.bak'';

    BACKUP DATABASE [CotizadorSeguros]
        TO DISK = @File
        WITH DIFFERENTIAL, INIT, COMPRESSION, CHECKSUM,
             NAME = N''CotizadorSeguros - Diff'',
             STATS = 10;
    ',
        @retry_attempts = 1,
        @retry_interval = 5;

    EXEC msdb.dbo.sp_add_schedule
        @schedule_name = N'CotizadorSeguros - L a S 02:00',
        @freq_type = 8,           -- weekly
        @freq_interval = 126,     -- 2+4+8+16+32+64 = lunes a sabado
        @freq_recurrence_factor = 1,
        @active_start_time = 020000;

    EXEC msdb.dbo.sp_attach_schedule
        @job_name = N'CotizadorSeguros - Backup DIFF',
        @schedule_name = N'CotizadorSeguros - L a S 02:00';

    EXEC msdb.dbo.sp_add_jobserver
        @job_name = N'CotizadorSeguros - Backup DIFF';
END
GO

-- =============================================================================
-- 3. Job LOG - cada 4 horas, retencion 48 horas
-- =============================================================================
IF '$(CREAR_JOBS_BACKUP)' = '1'
BEGIN
    IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup LOG')
        EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup LOG';

    EXEC msdb.dbo.sp_add_job
        @job_name = N'CotizadorSeguros - Backup LOG',
        @description = N'Backup de log de transacciones cada 4 horas. RPO=4hs.',
        @enabled = 1,
        @notify_level_eventlog = 2;

    EXEC msdb.dbo.sp_add_jobstep
        @job_name = N'CotizadorSeguros - Backup LOG',
        @step_name = N'Backup LOG',
        @subsystem = N'TSQL',
        @database_name = N'master',
        @command = N'
    DECLARE @File NVARCHAR(260) =
        N''C:\Backups\CotizadorSeguros\LOG_'' +
        CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
        REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
        N''.trn'';

    BACKUP LOG [CotizadorSeguros]
        TO DISK = @File
        WITH INIT, COMPRESSION, CHECKSUM,
             NAME = N''CotizadorSeguros - Log'',
             STATS = 10;
    ',
        @retry_attempts = 1,
        @retry_interval = 5;

    EXEC msdb.dbo.sp_add_schedule
        @schedule_name = N'CotizadorSeguros - Cada 4 horas',
        @freq_type = 4,             -- daily
        @freq_interval = 1,
        @freq_subday_type = 8,      -- hours
        @freq_subday_interval = 4,
        @active_start_time = 0;

    EXEC msdb.dbo.sp_attach_schedule
        @job_name = N'CotizadorSeguros - Backup LOG',
        @schedule_name = N'CotizadorSeguros - Cada 4 horas';

    EXEC msdb.dbo.sp_add_jobserver
        @job_name = N'CotizadorSeguros - Backup LOG';
END
GO

IF '$(CREAR_JOBS_BACKUP)' = '1'
    PRINT '[3/3] Jobs de backup creados: FULL (domingos 02:00), DIFF (L a S 02:00), LOG (cada 4 h).';
ELSE
    PRINT '[3/3] Jobs de backup: omitidos (CREAR_JOBS_BACKUP = 0).';
GO

-- =============================================================================
-- VERIFICACION FINAL: corta con error si algo no quedo como la app lo espera
-- =============================================================================
USE CotizadorSeguros;
GO
DECLARE @tablas INT = (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0);
DECLARE @vistas INT = (SELECT COUNT(*) FROM sys.views WHERE name IN ('VW_ClienteCompleto', 'VW_PolizaActiva'));
DECLARE @snapshot TINYINT = (SELECT snapshot_isolation_state FROM sys.databases WHERE name = DB_NAME());

-- Ida y vuelta del cifrado con la clave del motor (igual que la app).
OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
DECLARE @cifrado VARBINARY(MAX) = ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), N'prueba');
CLOSE SYMMETRIC KEY ClaveInsurMaster;
DECLARE @descifrado NVARCHAR(50) =
    CONVERT(NVARCHAR(50), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, @cifrado));

-- El hash del DNI tiene que ser determinista (es lo que hace cumplir el UNIQUE).
DECLARE @hashOk BIT = CASE WHEN dbo.fn_HashDni(N'30456789') = dbo.fn_HashDni(N'30456789') THEN 1 ELSE 0 END;

PRINT CONCAT('  Tablas: ', @tablas, ' (esperadas 36) | Vistas: ', @vistas, ' (esperadas 2)');
PRINT CONCAT('  Snapshot isolation: ', IIF(@snapshot = 1, 'ON', 'OFF'),
             ' | Cifrado AES-256: ', IIF(@descifrado = N'prueba', 'OK', 'FALLA'),
             ' | fn_HashDni: ', IIF(@hashOk = 1, 'OK', 'FALLA'));

IF @tablas <> 36 OR @vistas <> 2 OR @snapshot <> 1 OR ISNULL(@descifrado, N'') <> N'prueba' OR @hashOk <> 1
    RAISERROR('La verificacion final fallo: revisar los mensajes de arriba.', 16, 1);
ELSE
    PRINT '  Verificacion final OK.';
GO

USE master;
GO
PRINT '';
PRINT 'Listo. Proximo paso: levantar la app (CotizadorSeguros.sln). En el primer arranque';
PRINT 'DatosSemilla carga usuarios, catalogos, transacciones de ejemplo e idiomas.';
PRINT 'Si se creo insurmaster_app, la cadena de conexion va en la variable INSURMASTER_DB:';
PRINT '  Server=<servidor>;Database=CotizadorSeguros;User Id=insurmaster_app;Password=<APP_PASSWORD>;Encrypt=True;TrustServerCertificate=True';
GO

-- =============================================================================
-- ANEXO 1. Procedimiento de RESTORE (referencia, ejecutar manualmente ante incidente)
-- =============================================================================
/*
-- Paso 1: ultimo FULL
RESTORE DATABASE [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\FULL_<yyyyMMdd>_<HHmmss>.bak'
    WITH NORECOVERY, REPLACE;

-- Paso 2: ultimo DIFF anterior al incidente
RESTORE DATABASE [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\DIFF_<yyyyMMdd>_<HHmmss>.bak'
    WITH NORECOVERY;

-- Paso 3: logs posteriores en orden, con STOPAT al instante objetivo
RESTORE LOG [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\LOG_<yyyyMMdd>_<HHmmss>.trn'
    WITH NORECOVERY,
         STOPAT = '2026-05-24T15:30:00';
-- repetir para cada log necesario

-- Paso 4: finalizar
RESTORE DATABASE [CotizadorSeguros] WITH RECOVERY;

-- Paso 5: verificar integridad
DBCC CHECKDB(N'CotizadorSeguros') WITH NO_INFOMSGS;
*/

-- =============================================================================
-- ANEXO 2. Consultas para la defensa (correr DESPUES del primer arranque de la app)
-- =============================================================================
/*
USE CotizadorSeguros;

-- a) Cifrado en el motor: el dato crudo es VARBINARY ilegible...
SELECT TOP 3 Id, Dni, Nombre, Apellido FROM Cliente;
-- ...y la vista lo descifra con el certificado (DECRYPTBYKEYAUTOCERT).
SELECT * FROM VW_ClienteCompleto;

-- b) DNI unico sobre un dato cifrado: se busca por hash (firma con el certificado).
SELECT Id FROM Cliente WHERE DniHash = dbo.fn_HashDni(N'31163703');

-- c) Seguridad Composite: permisos efectivos (patentes) de cada usuario,
--    recorriendo familias anidadas.
WITH Arbol AS (
    SELECT uc.UsuarioId, c.Id, c.Nombre, c.TipoComponente, c.Codigo, 0 AS Nivel
    FROM UsuarioComponente uc JOIN Componente c ON c.Id = uc.ComponenteId
    UNION ALL
    SELECT a.UsuarioId, h.Id, h.Nombre, h.TipoComponente, h.Codigo, a.Nivel + 1
    FROM Arbol a
    JOIN FamiliaHijo fh ON fh.FamiliaId = a.Id
    JOIN Componente h   ON h.Id = fh.HijoId
)
SELECT u.NombreUsuario, a.Codigo AS Patente, a.Nombre
FROM Arbol a JOIN Usuario u ON u.Id = a.UsuarioId
WHERE a.TipoComponente = 'Patente'
GROUP BY u.NombreUsuario, a.Codigo, a.Nombre
ORDER BY u.NombreUsuario, a.Codigo;

-- d) Integridad: DVH por fila y DVV por tabla.
SELECT TOP 5 Id, NombreUsuario, DVH FROM Usuario;
SELECT Tabla, DVV, FechaCalculo FROM DigitoVerificador ORDER BY Tabla;

-- e) DEMO de manipulacion directa (despues, el Webmaster entra y usa "Recalcular"
--    en Mantenimiento; el resto de los usuarios no puede entrar mientras tanto):
-- UPDATE Producto SET PrimaBase = PrimaBase + 1 WHERE Id = 1;

-- f) Bitacora descifrada, ultimos 20 eventos.
SELECT TOP 20 Fecha, NombreUsuario, TipoEvento, Modulo, Severidad,
       CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, Descripcion)) AS Descripcion
FROM EventoBitacora ORDER BY Fecha DESC;

-- g) Versionado inmutable de polizas: revision 0 = emision, 1..n = endosos.
--    Estados: 1 Vigente, 2 Anulada, 3 Vencida, 4 Suspendida, 5 Cancelada, 6 Renovada.
SELECT p.NumeroPoliza, v.NumeroRevision, v.TipoEndoso, v.Estado, v.Prima, v.PrimaAjuste, v.FechaVigencia
FROM PolizaVersion v JOIN Poliza p ON p.Id = v.PolizaId
ORDER BY p.NumeroPoliza, v.NumeroRevision;

-- h) Backups que la pantalla de Restore ofrece (solo los del sistema).
SELECT bs.name, bs.type, bs.backup_finish_date, bmf.physical_device_name
FROM msdb.dbo.backupset bs
JOIN msdb.dbo.backupmediafamily bmf ON bs.media_set_id = bmf.media_set_id
WHERE bs.database_name = 'CotizadorSeguros'
  AND bs.name IN ('Manual webmaster', 'CotizadorSeguros - Full')
ORDER BY bs.backup_finish_date DESC;
*/
