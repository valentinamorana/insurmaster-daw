/*
================================================================================
  009 - Seguridad de usuarios, intentos de login, bloqueo de IP y chatbot
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE (una base nueva se crea con
  CotizadorSeguros_DDL.sql / InsurMaster_COMPLETO.sql, que ya traen todo esto).
  Idempotente: se puede correr mas de una vez.
    sqlcmd -S <servidor> -I -b -i 009_seguridad_intentos_chatbot.sql
  Despues reiniciar la app (siembra los textos nuevos y las respuestas del chatbot).

  Que hace:
    1. Usuario.BloqueoManual (RF-01): distingue el bloqueo manual del webmaster
       del bloqueo por intentos fallidos. Las filas existentes quedan en 0, y con 0
       el DVH de Usuario es el mismo de antes: no hay que recalcular nada.
    2. Patente BLOQUEAR_USUARIO colgada de la familia Webmaster (no del
       Administrador), con su DVH y el DVV de Componente y FamiliaHijo.
    3. Funcion dbo.fn_HashIp y tabla IntentoLogin (RF-02), sellada con DVH
       generico, con su DVV inicial ("v2:", tabla vacia).
    3b. Tabla BloqueoIp (RF-03) y los umbrales SEGURIDAD_IP_* en Configuracion.
    3c. Tabla ChatbotRespuesta (RF-04) y patente ABM_CHATBOT para el Administrador.
    4. DNI de los clientes de ejemplo (semilla y demo) a 8 digitos coherentes con
       la fecha de nacimiento (RF-05), con su DniHash, DVH y el DVV de Cliente.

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

-- Mismo hash que VerificadorIntegridad.Sha256Hex: SHA-256 del texto en UTF-8, hex
-- en minusculas. Se borra al final.
CREATE OR ALTER FUNCTION dbo.tmp009_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO
-- bool.ToString() de .NET, como lo serializa VerificadorIntegridad.
CREATE OR ALTER FUNCTION dbo.tmp009_Bit (@b BIT) RETURNS NVARCHAR(5) AS
BEGIN
    RETURN CASE WHEN @b = 1 THEN N'True' ELSE N'False' END;
END
GO

-- ---------------------------------------------------------------------------
-- 1. Usuario.BloqueoManual (RF-01)
-- ---------------------------------------------------------------------------
IF COL_LENGTH('Usuario', 'BloqueoManual') IS NULL
    ALTER TABLE Usuario ADD BloqueoManual BIT NOT NULL
        CONSTRAINT DF_Usuario_BloqueoManual DEFAULT 0;
GO

-- ---------------------------------------------------------------------------
-- 2. Patentes nuevas y su familia (mismo resultado que DatosSemilla.PatentesNuevas)
-- ---------------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.tmp009_AgregarPatente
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

    DECLARE @DvvComp NVARCHAR(64) = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente));
    DECLARE @DvvFh   NVARCHAR(64) = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo));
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
    UPDATE Componente SET DVH = dbo.tmp009_Sha(CONCAT(Id, N'|', Nombre, N'|', TipoComponente, N'|', Codigo, N'|',
        dbo.tmp009_Bit(EsSistema), N'|', dbo.tmp009_Bit(Activo), N'|'))
    WHERE Id = @Id;

    DECLARE @FamiliaId INT = (SELECT Id FROM Componente WHERE TipoComponente = N'Familia' AND Nombre = @Familia AND EsSistema = 1);
    IF @FamiliaId IS NOT NULL
        INSERT INTO FamiliaHijo (FamiliaId, HijoId, DVH)
        VALUES (@FamiliaId, @Id, dbo.tmp009_Sha(CONCAT(@FamiliaId, N'|', @Id, N'|')));

    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente))
    WHERE Tabla = N'Componente';
    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo))
    WHERE Tabla = N'FamiliaHijo';
    COMMIT;
    PRINT CONCAT('Patente ', @Codigo, ' agregada', CASE WHEN @FamiliaId IS NULL THEN ' (sin familia: no existe ' + @Familia + ')' ELSE ' a ' + @Familia END, '.');
END
GO

EXEC dbo.tmp009_AgregarPatente N'BLOQUEAR_USUARIO', N'Bloqueo y desbloqueo de usuarios', N'Webmaster';
EXEC dbo.tmp009_AgregarPatente N'ABM_CHATBOT', N'Administracion del asistente de ayuda', N'Administrador';
GO

-- ---------------------------------------------------------------------------
-- 3. Intentos de login (RF-02): dbo.fn_HashIp y tabla IntentoLogin
-- ---------------------------------------------------------------------------
-- Hash de la IP con la clave del certificado (como fn_HashDni): agrupa por IP sin
-- guardarla en claro, y no se revierte probando las 2^32 IPv4.
CREATE OR ALTER FUNCTION dbo.fn_HashIp (@Ip NVARCHAR(64)) RETURNS VARBINARY(32) AS
BEGIN
    RETURN HASHBYTES('SHA2_256', SIGNBYCERT(CERT_ID('CertInsurMaster'), N'IP:' + LOWER(@Ip)));
END
GO

IF OBJECT_ID('IntentoLogin', 'U') IS NULL
BEGIN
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
            'UsuarioBloqueado', 'ContrasenaIncorrecta', 'FilaAlterada', 'IntegridadComprometida', 'IpBloqueada', 'Exitoso'))
    );
    CREATE INDEX IX_IntentoLogin_Fecha   ON IntentoLogin(Fecha DESC);
    CREATE INDEX IX_IntentoLogin_Usuario ON IntentoLogin(UsuarioId, Id);
    CREATE INDEX IX_IntentoLogin_IpHash  ON IntentoLogin(IpHash, Fecha);
END
GO

-- ---------------------------------------------------------------------------
-- 3b. IP bloqueadas por actividad sospechosa (RF-03)
-- ---------------------------------------------------------------------------
IF OBJECT_ID('BloqueoIp', 'U') IS NULL
BEGIN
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
END
GO

-- Umbrales de la deteccion (DetectorActividadSospechosa), editables en Configuracion.
-- No se pisan si ya existen. Con el 011 aplicado la tabla esta sellada y no se
-- escribe por SQL: si falta una clave la app usa su valor por defecto.
IF OBJECT_ID('Configuracion', 'U') IS NOT NULL AND COL_LENGTH('Configuracion', 'DVH') IS NULL
BEGIN
    INSERT INTO Configuracion (Clave, Valor)
    SELECT v.Clave, v.Valor FROM (VALUES
        (N'SEGURIDAD_IP_FALLOS', N'10'), (N'SEGURIDAD_IP_USUARIOS', N'3'),
        (N'SEGURIDAD_IP_VENTANA_MINUTOS', N'5'), (N'SEGURIDAD_IP_BLOQUEO_MINUTOS', N'15')) AS v(Clave, Valor)
    WHERE NOT EXISTS (SELECT 1 FROM Configuracion c WHERE c.Clave = v.Clave);
END
GO

-- ---------------------------------------------------------------------------
-- 3c. Respuestas del asistente de ayuda (RF-04). Las filas las siembra la app al
--     arrancar (DatosSemilla.SembrarChatbot), junto con sus textos.
-- ---------------------------------------------------------------------------
IF OBJECT_ID('ChatbotRespuesta', 'U') IS NULL
BEGIN
    CREATE TABLE ChatbotRespuesta (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        PalabrasClave       NVARCHAR(400)   NOT NULL,
        Pregunta            NVARCHAR(100)   NOT NULL,
        Respuesta           NVARCHAR(100)   NOT NULL,
        PatenteRequerida    NVARCHAR(50)    NULL,
        Activo              BIT             NOT NULL CONSTRAINT DF_ChatbotRespuesta_Activo DEFAULT 1,
        DVH                 NVARCHAR(64)    NULL,
        CONSTRAINT PK_ChatbotRespuesta PRIMARY KEY (Id),
        CONSTRAINT UQ_ChatbotRespuesta_Pregunta UNIQUE (Pregunta)
    );
END
GO

-- ---------------------------------------------------------------------------
-- DVV de las tablas nuevas. Una tabla vacia tiene DVV "v2:" (DVV encadenado sin
-- filas, ver DigitoVerificadorFila): la app no crea un DVV que falta, y sin el la
-- verificacion informaria la tabla. Solo si la tabla esta vacia: si ya tiene filas
-- y le falta el DVV, lo tiene que informar la verificacion.
-- ---------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'IntentoLogin')
   AND NOT EXISTS (SELECT 1 FROM IntentoLogin)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'IntentoLogin', N'v2:');
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'BloqueoIp')
   AND NOT EXISTS (SELECT 1 FROM BloqueoIp)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'BloqueoIp', N'v2:');
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'ChatbotRespuesta')
   AND NOT EXISTS (SELECT 1 FROM ChatbotRespuesta)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'ChatbotRespuesta', N'v2:');
GO

-- ---------------------------------------------------------------------------
-- 4. DNI de los clientes de ejemplo (RF-05)
-- ---------------------------------------------------------------------------
-- Los clientes de la semilla y de los datos de demo pasan a DNI de 8 digitos
-- coherentes con su fecha de nacimiento (tabla de tramos de PadronSimulado). En una
-- base existente se reemplazan aca: si no, el padron ya no los reconoce y la carga de
-- datos de demo (Debug) los volveria a dar de alta con el DNI nuevo.
-- Se cambia Dni (cifrado), DniHash y el DVH de la fila, y despues el DVV de Cliente.
-- Solo si la tabla Cliente esta integra (DVV) y la fila tambien (su DVH coincide):
-- una fila adulterada no se vuelve a sellar. Los eventos viejos de la bitacora que
-- nombran el DNI anterior quedan como estan (son historia, y estan sellados).
CREATE OR ALTER FUNCTION dbo.tmp009_Desc (@c VARBINARY(MAX)) RETURNS NVARCHAR(MAX) AS
BEGIN
    RETURN CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, @c));
END
GO
-- VerificadorIntegridad.CalcularDVH(Cliente), con el DNI que se indique.
-- Con el 014 ya aplicado, Cliente no tiene CantidadSiniestros y su DVH tampoco la incluye:
-- va con EXEC para que este script se pueda volver a correr.
DECLARE @Funcion NVARCHAR(MAX) = N'CREATE OR ALTER FUNCTION dbo.tmp009_DvhCliente (@Id INT, @Dni NVARCHAR(50)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN (SELECT dbo.tmp009_Sha(CONCAT(Id, N''|'', @Dni, N''|'', dbo.tmp009_Desc(Nombre), N''|'', dbo.tmp009_Desc(Apellido), N''|'',
        CONVERT(CHAR(8), FechaNacimiento, 112), N''|'', dbo.tmp009_Bit(AntecedentesNegativos), N''|'', CantidadSiniestros, N''|'',
        dbo.tmp009_Bit(Activo), N''|'', dbo.tmp009_Desc(Email), N''|'', dbo.tmp009_Desc(Telefono), N''|'', dbo.tmp009_Desc(Direccion), N''|'',
        dbo.tmp009_Desc(CodigoPostal), N''|'', dbo.tmp009_Bit(Validado), N''|'', dbo.tmp009_Bit(RequiereAprobacionEspecial), N''|''))
        FROM Cliente WHERE Id = @Id);
END';
IF COL_LENGTH('Cliente', 'CantidadSiniestros') IS NULL
    SET @Funcion = REPLACE(@Funcion, N'CantidadSiniestros, N''|'',', N'');
EXEC (@Funcion);
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @r INT;
EXEC @r = sp_getapplock @Resource = N'DVH:Cliente', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de Cliente.', 16, 1); END
ELSE
BEGIN
    DECLARE @Dnis TABLE (Viejo NVARCHAR(20) PRIMARY KEY, Nuevo NVARCHAR(20) NOT NULL);
    INSERT INTO @Dnis (Viejo, Nuevo) VALUES
        (N'304567899', N'31163703'), (N'201112222', N'37843948'), (N'278883337', N'20622679'),
        (N'9901472583', N'33704440'), (N'9902583614', N'28377109'), (N'9903694725', N'38731598'),
        (N'9904715836', N'24313359'), (N'9905826947', N'18872392'), (N'9906937158', N'40855667'),
        (N'9907148269', N'27535914'), (N'9908259371', N'23004037'), (N'9909361482', N'31313072'),
        (N'9910472593', N'26667559'), (N'9911583614', N'37173562'), (N'9912694725', N'16949263'),
        (N'9913715836', N'29235570'), (N'9914826947', N'41319855'), (N'9915937158', N'25626364'),
        (N'9916148269', N'21094487'), (N'9917259371', N'35388370'), (N'9918361482', N'27939827'),
        (N'9919472593', N'13862498'), (N'9920583614', N'22512441'), (N'9921694725', N'30442686'),
        (N'9922715836', N'19357781');

    DECLARE @Cambios TABLE (Id INT PRIMARY KEY, Nuevo NVARCHAR(20) NOT NULL);
    INSERT INTO @Cambios (Id, Nuevo)
    SELECT c.Id, d.Nuevo
    FROM Cliente c JOIN @Dnis d ON c.DniHash = dbo.fn_HashDni(d.Viejo)
    WHERE c.DVH = dbo.tmp009_DvhCliente(c.Id, d.Viejo)                                 -- fila integra
      AND NOT EXISTS (SELECT 1 FROM Cliente o WHERE o.DniHash = dbo.fn_HashDni(d.Nuevo));  -- DNI nuevo libre

    IF EXISTS (SELECT 1 FROM @Cambios)
    BEGIN
        DECLARE @DvvCliente NVARCHAR(64) = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Cliente));
        IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Cliente' AND DVV = @DvvCliente)
        BEGIN
            ROLLBACK;
            RAISERROR('El DVV de Cliente no coincide con sus filas: no se cambiaron los DNI de ejemplo. Verifica la integridad desde la app.', 16, 1);
        END
        ELSE
        BEGIN
            OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
            UPDATE c SET Dni = ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), CONVERT(NVARCHAR(MAX), x.Nuevo)),
                         DniHash = dbo.fn_HashDni(x.Nuevo)
            FROM Cliente c JOIN @Cambios x ON x.Id = c.Id;
            UPDATE c SET DVH = dbo.tmp009_DvhCliente(c.Id, x.Nuevo)
            FROM Cliente c JOIN @Cambios x ON x.Id = c.Id;
            UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
                DVV = dbo.tmp009_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Cliente))
            WHERE Tabla = N'Cliente';
            CLOSE SYMMETRIC KEY ClaveInsurMaster;
            COMMIT;
            DECLARE @n INT = (SELECT COUNT(*) FROM @Cambios);
            PRINT CONCAT('DNI de clientes de ejemplo actualizados: ', @n, '.');
        END
    END
    ELSE COMMIT;
END
GO

-- ---------------------------------------------------------------------------
-- Limpieza
-- ---------------------------------------------------------------------------
DROP PROCEDURE IF EXISTS dbo.tmp009_AgregarPatente;
DROP FUNCTION IF EXISTS dbo.tmp009_DvhCliente;
DROP FUNCTION IF EXISTS dbo.tmp009_Desc;
DROP FUNCTION IF EXISTS dbo.tmp009_Sha;
DROP FUNCTION IF EXISTS dbo.tmp009_Bit;
GO
PRINT '009 aplicado.';
GO
