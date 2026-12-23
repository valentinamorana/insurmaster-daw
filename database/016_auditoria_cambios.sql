/*
================================================================================
  016 - Historial de cambios campo por campo (M-05)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 015 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 016_auditoria_cambios.sql
  Parar la app antes de correrlo y levantar despues la version nueva.

  Que hace: crea la tabla AuditoriaCambio (DVH generico), vacia. El historial empieza
  con los cambios que se hagan desde ahora.

  Si AuditoriaCambio no existe pero ya tiene DVV, alguien la borro por fuera de la app: el
  script se detiene sin cambiar nada y hay que revisarla desde la verificacion de integridad.

  DESPUES DE CORRERLO, HACER UN BACKUP NUEVO: la pantalla de restore rechaza los
  backups anteriores a este script (no tienen las tablas que la app necesita).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('Cuota', 'U') IS NULL OR OBJECT_ID('Configuracion', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 015 (o uno anterior): correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('AuditoriaCambio', 'U') IS NULL AND EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'AuditoriaCambio')
BEGIN
    RAISERROR('AuditoriaCambio no existe pero tiene DVV: se borro por fuera de la app. No se recrea; revisar la verificacion de integridad.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('AuditoriaCambio', 'U') IS NULL
BEGIN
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
    PRINT 'Tabla AuditoriaCambio creada.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditoriaCambio_Registro')
    CREATE INDEX IX_AuditoriaCambio_Registro ON AuditoriaCambio(Tabla, RegistroId, Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditoriaCambio_Fecha')
    CREATE INDEX IX_AuditoriaCambio_Fecha ON AuditoriaCambio(Fecha);
GO

-- DVV inicial: tabla vacia, "v2:" (como DAL_DigitoVerificador.SembrarDvvTablasVacias).
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'AuditoriaCambio') AND NOT EXISTS (SELECT 1 FROM AuditoriaCambio)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'AuditoriaCambio', N'v2:');
GO

PRINT '016 aplicado. Levantar la version nueva de la aplicacion y HACER UN BACKUP NUEVO: los anteriores a este script ya no se pueden restaurar desde la app.';
GO
SET NOEXEC OFF;
GO
