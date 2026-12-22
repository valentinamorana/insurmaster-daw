/*
================================================================================
  010 - Incidencias, recuperacion de contrasena y reportes
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 009 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / InsurMaster_COMPLETO.sql, que ya
  traen todo esto). Idempotente: se puede correr mas de una vez.
    sqlcmd -S <servidor> -I -b -i 010_incidencias_recuperacion.sql
  Despues reiniciar la app (siembra los textos nuevos).

  Que hace:
    1. Tablas Incidencia e IncidenciaHistorial (RF-06), selladas con DVH generico,
       con su DVV inicial ("v2:", tablas vacias).
    2. Patente GESTIONAR_INCIDENCIAS colgada de la familia Webmaster, con su DVH y
       el DVV de Componente y FamiliaHijo.
    3. Tabla RecuperacionClave (RF-07), sellada, y el vencimiento del link
       (RECUPERACION_MINUTOS = 30) en Configuracion.
    4. Patente VER_REPORTES (RF-08) colgada de las familias Administrador y Supervisor.
    5. Configuracion SESION_MINUTOS (20) y LOGIN_INTENTOS_BLOQUEO (3) del webmaster (RF-09) y
       (el mensaje de login fallido con los intentos configurados lo actualiza la app).

  Las patentes se agregan solo si los DVV actuales de Componente y FamiliaHijo
  coinciden con sus filas: recalcularlos sobre una tabla adulterada la daria por
  buena. Si no coinciden, el script se detiene sin cambiar nada de eso y hay que
  correr la verificacion de integridad desde la app.
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('ChatbotRespuesta', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 009: correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Mismo hash que VerificadorIntegridad.Sha256Hex: SHA-256 del texto en UTF-8, hex
-- en minusculas. Se borra al final.
CREATE OR ALTER FUNCTION dbo.tmp010_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO
-- bool.ToString() de .NET, como lo serializa VerificadorIntegridad.
CREATE OR ALTER FUNCTION dbo.tmp010_Bit (@b BIT) RETURNS NVARCHAR(5) AS
BEGIN
    RETURN CASE WHEN @b = 1 THEN N'True' ELSE N'False' END;
END
GO

-- ---------------------------------------------------------------------------
-- 1. Incidencias (RF-06)
-- ---------------------------------------------------------------------------
IF OBJECT_ID('Incidencia', 'U') IS NULL
BEGIN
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
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Incidencia_Pendientes')
    CREATE INDEX IX_Incidencia_Pendientes ON Incidencia(Tipo, Fuente, Estado, FechaUltimoEvento);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Incidencia_ReportadaPor')
    CREATE INDEX IX_Incidencia_ReportadaPor ON Incidencia(ReportadaPor, FechaDeteccion);
GO

IF OBJECT_ID('IncidenciaHistorial', 'U') IS NULL
BEGIN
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
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_IncidenciaHistorial_Incidencia')
    CREATE INDEX IX_IncidenciaHistorial_Incidencia ON IncidenciaHistorial(IncidenciaId, Id);
GO

-- DVV inicial de las tablas nuevas: vacias, "v2:" (como DAL_DigitoVerificador.SembrarDvvTablasVacias).
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Incidencia')
   AND NOT EXISTS (SELECT 1 FROM Incidencia)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'Incidencia', N'v2:');
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'IncidenciaHistorial')
   AND NOT EXISTS (SELECT 1 FROM IncidenciaHistorial)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'IncidenciaHistorial', N'v2:');
GO

-- ---------------------------------------------------------------------------
-- 2. Patentes nuevas y su familia (mismo resultado que DatosSemilla.PatentesNuevas)
-- ---------------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.tmp010_AgregarPatente
    @Codigo NVARCHAR(50), @Nombre NVARCHAR(100), @Familia NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM Componente WHERE Codigo = @Codigo) RETURN;

    BEGIN TRANSACTION;
    -- Mismo lock que toma la app al escribir estas tablas (BaseDAL / VerificadorIntegridad).
    DECLARE @r INT;
    EXEC @r = sp_getapplock @Resource = N'DVH:Componente', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de Componente.', 16, 1); RETURN; END
    EXEC @r = sp_getapplock @Resource = N'DVH:FamiliaHijo', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de FamiliaHijo.', 16, 1); RETURN; END

    IF EXISTS (SELECT 1 FROM Componente WHERE Codigo = @Codigo) BEGIN COMMIT; RETURN; END

    DECLARE @DvvComp NVARCHAR(64) = dbo.tmp010_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente));
    DECLARE @DvvFh   NVARCHAR(64) = dbo.tmp010_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo));
    IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Componente' AND DVV = @DvvComp)
       OR NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'FamiliaHijo' AND DVV = @DvvFh)
    BEGIN
        ROLLBACK;
        RAISERROR('Los DVV de Componente o FamiliaHijo no coinciden con sus filas: no se agrego %s. Verifica la integridad desde la app.', 16, 1, @Codigo);
        RETURN;
    END

    INSERT INTO Componente (Nombre, TipoComponente, Codigo, EsSistema, FechaCreacion, Activo)
    VALUES (@Nombre, N'Patente', @Codigo, 1, GETDATE(), 1);
    DECLARE @Id INT = SCOPE_IDENTITY();
    -- VerificadorIntegridad.CalcularDVH(Componente): Id|Nombre|TipoComponente|Codigo|EsSistema|Activo|
    UPDATE Componente SET DVH = dbo.tmp010_Sha(CONCAT(Id, N'|', Nombre, N'|', TipoComponente, N'|', Codigo, N'|',
        dbo.tmp010_Bit(EsSistema), N'|', dbo.tmp010_Bit(Activo), N'|'))
    WHERE Id = @Id;

    -- Una o varias familias separadas por coma (VER_REPORTES: Administrador,Supervisor).
    INSERT INTO FamiliaHijo (FamiliaId, HijoId, DVH)
    SELECT f.Id, @Id, dbo.tmp010_Sha(CONCAT(f.Id, N'|', @Id, N'|'))
    FROM Componente f
    WHERE f.TipoComponente = N'Familia' AND f.EsSistema = 1
      AND N',' + REPLACE(@Familia, N' ', N'') + N',' LIKE N'%,' + f.Nombre + N',%';
    DECLARE @Vinculos INT = @@ROWCOUNT;

    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp010_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente))
    WHERE Tabla = N'Componente';
    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp010_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo))
    WHERE Tabla = N'FamiliaHijo';
    COMMIT;
    PRINT CONCAT('Patente ', @Codigo, ' agregada a ', @Vinculos, ' familia(s) de: ', @Familia, '.');
END
GO

EXEC dbo.tmp010_AgregarPatente N'GESTIONAR_INCIDENCIAS', N'Gestion de incidencias', N'Webmaster';
EXEC dbo.tmp010_AgregarPatente N'VER_REPORTES', N'Ver reportes de gestion', N'Administrador,Supervisor';
GO

-- ---------------------------------------------------------------------------
-- 3. Recuperacion de contrasena (RF-07): tabla RecuperacionClave y su vencimiento
-- ---------------------------------------------------------------------------
IF OBJECT_ID('RecuperacionClave', 'U') IS NULL
BEGIN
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
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RecuperacionClave_Usuario')
    CREATE INDEX IX_RecuperacionClave_Usuario ON RecuperacionClave(UsuarioId, FechaCreacion);
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'RecuperacionClave')
   AND NOT EXISTS (SELECT 1 FROM RecuperacionClave)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'RecuperacionClave', N'v2:');
GO

-- Minutos de vigencia del link (BO_RecuperacionClave). No se pisa si ya existe.
-- Con el 011 aplicado la tabla esta sellada y no se escribe por SQL (ver punto 4).
IF COL_LENGTH('Configuracion', 'DVH') IS NULL AND NOT EXISTS (SELECT 1 FROM Configuracion WHERE Clave = N'RECUPERACION_MINUTOS')
    INSERT INTO Configuracion (Clave, Valor) VALUES (N'RECUPERACION_MINUTOS', N'30');
GO

-- ---------------------------------------------------------------------------
-- 4. Configuracion del webmaster (RF-09): tiempo de sesion e intentos antes del
--    bloqueo, con los valores que el sistema usaba fijos. No se pisan si existen.
--    El mensaje de login fallido con los intentos configurados lo actualiza la app
--    al arrancar (DatosSemilla, sellando la fila): Traduccion tiene DVH y cambiarla
--    por SQL la dejaria adulterada.
-- ---------------------------------------------------------------------------
IF COL_LENGTH('Configuracion', 'DVH') IS NULL AND NOT EXISTS (SELECT 1 FROM Configuracion WHERE Clave = N'SESION_MINUTOS')
    INSERT INTO Configuracion (Clave, Valor) VALUES (N'SESION_MINUTOS', N'20');
IF COL_LENGTH('Configuracion', 'DVH') IS NULL AND NOT EXISTS (SELECT 1 FROM Configuracion WHERE Clave = N'LOGIN_INTENTOS_BLOQUEO')
    INSERT INTO Configuracion (Clave, Valor) VALUES (N'LOGIN_INTENTOS_BLOQUEO', N'3');

GO

-- ---------------------------------------------------------------------------
-- Limpieza
-- ---------------------------------------------------------------------------
DROP PROCEDURE IF EXISTS dbo.tmp010_AgregarPatente;
DROP FUNCTION IF EXISTS dbo.tmp010_Sha;
DROP FUNCTION IF EXISTS dbo.tmp010_Bit;
GO
PRINT '010 aplicado. Reiniciar la aplicacion.';
GO
SET NOEXEC OFF;
GO
