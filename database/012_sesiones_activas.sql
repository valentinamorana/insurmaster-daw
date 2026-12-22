/*
================================================================================
  012 - Sesiones activas (M-06)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 011 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 012_sesiones_activas.sql
  Despues reiniciar la app (siembra los textos nuevos).

  Que hace:
    Tabla SesionActiva: una fila por cada inicio de sesion, con el hash del token
    (nunca el token), la IP y el navegador cifrados, el ultimo acceso y el cierre
    (cuando, quien y por que). Sellada con DVH generico; su DVV inicial es el de
    una tabla vacia ("v2:").

  Si la tabla ya existe no se toca. Si no existe pero ya hay un DVV para ella,
  alguien la borro por fuera de la app: el script se detiene sin cambiar nada
  (crearla vacia con un DVV nuevo taparia el borrado) y hay que revisarla desde la
  verificacion de integridad.
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF COL_LENGTH('Configuracion', 'DVH') IS NULL
BEGIN
    RAISERROR('Falta el script 011: correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('SesionActiva', 'U') IS NULL AND EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'SesionActiva')
BEGIN
    RAISERROR('SesionActiva no existe pero tiene DVV: se borro por fuera de la app. No se recrea; revisar la verificacion de integridad.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('SesionActiva', 'U') IS NULL
BEGIN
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
    PRINT 'Tabla SesionActiva creada.';
END
ELSE
    PRINT 'SesionActiva ya existia: sin cambios.';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SesionActiva_Usuario')
    CREATE INDEX IX_SesionActiva_Usuario ON SesionActiva(UsuarioId, CerradaEn);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SesionActiva_Abiertas')
    CREATE INDEX IX_SesionActiva_Abiertas ON SesionActiva(CerradaEn, UltimoAcceso);
GO

-- DVV inicial: tabla vacia, "v2:" (como DAL_DigitoVerificador.SembrarDvvTablasVacias).
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'SesionActiva')
   AND NOT EXISTS (SELECT 1 FROM SesionActiva)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'SesionActiva', N'v2:');
GO

PRINT '012 aplicado. Reiniciar la aplicacion.';
GO
SET NOEXEC OFF;
GO
