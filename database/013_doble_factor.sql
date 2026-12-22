/*
================================================================================
  013 - Doble factor TOTP (M-02)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 012 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 013_doble_factor.sql
  Despues reiniciar la app (siembra los textos nuevos).

  Que hace:
    1. Tabla UsuarioDobleFactor: el secreto TOTP de cada usuario (cifrado), si ya
       confirmo el alta y el ultimo periodo de 30 s aceptado. Sellada (DVH generico).
    2. Tabla CodigoRecuperacion: el hash de cada codigo de recuperacion de un solo
       uso. Sellada (DVH generico).
    3. Motivo nuevo de los intentos de login: CodigoDobleFactorIncorrecto (CHECK de
       IntentoLogin). Las filas existentes no cambian.

  Si una de las tablas no existe pero ya tiene DVV, alguien la borro por fuera de la
  app: el script se detiene sin cambiar nada y hay que revisarla desde la
  verificacion de integridad.

  Despues de correrlo, el webmaster y quien tenga ABM_USUARIO dan de alta el doble
  factor en su proximo inicio de sesion (con Google Authenticator, Microsoft
  Authenticator u otra app compatible).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('SesionActiva', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 012: correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

IF (OBJECT_ID('UsuarioDobleFactor', 'U') IS NULL AND EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'UsuarioDobleFactor'))
   OR (OBJECT_ID('CodigoRecuperacion', 'U') IS NULL AND EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'CodigoRecuperacion'))
BEGIN
    RAISERROR('UsuarioDobleFactor o CodigoRecuperacion no existe pero tiene DVV: se borro por fuera de la app. No se recrea; revisar la verificacion de integridad.', 16, 1);
    SET NOEXEC ON;
END
GO

-- ---------------------------------------------------------------------------
-- 1 y 2. Tablas
-- ---------------------------------------------------------------------------
IF OBJECT_ID('UsuarioDobleFactor', 'U') IS NULL
BEGIN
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
    PRINT 'Tabla UsuarioDobleFactor creada.';
END
GO
IF OBJECT_ID('CodigoRecuperacion', 'U') IS NULL
BEGIN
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
    PRINT 'Tabla CodigoRecuperacion creada.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CodigoRecuperacion_Usuario')
    CREATE INDEX IX_CodigoRecuperacion_Usuario ON CodigoRecuperacion(UsuarioId, UsadoEn);
GO

-- DVV inicial: tablas vacias, "v2:" (como DAL_DigitoVerificador.SembrarDvvTablasVacias).
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'UsuarioDobleFactor')
   AND NOT EXISTS (SELECT 1 FROM UsuarioDobleFactor)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'UsuarioDobleFactor', N'v2:');
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'CodigoRecuperacion')
   AND NOT EXISTS (SELECT 1 FROM CodigoRecuperacion)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'CodigoRecuperacion', N'v2:');
GO

-- ---------------------------------------------------------------------------
-- 3. Motivo CodigoDobleFactorIncorrecto en los intentos de login
-- ---------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_IntentoLogin_Motivo' AND definition LIKE '%CodigoDobleFactorIncorrecto%')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_IntentoLogin_Motivo')
        ALTER TABLE IntentoLogin DROP CONSTRAINT CK_IntentoLogin_Motivo;
    ALTER TABLE IntentoLogin ADD CONSTRAINT CK_IntentoLogin_Motivo CHECK (Motivo IN ('CredencialesVacias', 'UsuarioInexistente', 'UsuarioInactivo',
        'UsuarioBloqueado', 'ContrasenaIncorrecta', 'FilaAlterada', 'IntegridadComprometida', 'IpBloqueada', 'Exitoso',
        'CodigoDobleFactorIncorrecto'));
    PRINT 'CHECK de IntentoLogin.Motivo actualizado.';
END
GO

PRINT '013 aplicado. Reiniciar la aplicacion.';
GO
SET NOEXEC OFF;
GO
