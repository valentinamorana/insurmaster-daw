/*
================================================================================
  011 - Configuracion sellada con DVH
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 010 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / InsurMaster_COMPLETO.sql, que ya
  traen todo esto). Idempotente: se puede correr mas de una vez.
    sqlcmd -S <servidor> -I -b -i 011_configuracion_dvh.sql
  Despues reiniciar la app.

  Que hace:
    La tabla Configuracion guarda parametros de seguridad (tiempo de sesion,
    intentos antes del bloqueo, umbrales de bloqueo de IP, vencimiento del link de
    recuperacion). Pasa a estar protegida como las demas:
      - columnas Id (identity, orden del DVV encadenado) y DVH;
      - DVH generico de cada fila (DigitoVerificadorFila.Calcular) y su DVV
        encadenado en DigitoVerificador, en una sola transaccion con el bloqueo
        de la tabla que usa la app.

  Si la tabla no tiene DVH pero YA tiene DVV, estuvo sellada y alguien le quito
  las columnas: el script se detiene sin cambiar nada (sellarla daria por bueno
  lo que se haya modificado). Hay que revisarla desde la verificacion de la app.

  La app hace lo mismo sola al arrancar y despues de restaurar un backup anterior
  a este script (DAL_Configuracion.AsegurarTabla).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('RecuperacionClave', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 010: correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Mismo hash que DigitoVerificadorFila.Sha256Hex: SHA-256 del texto en UTF-8, hex
-- en minusculas. Se borra al final.
CREATE OR ALTER FUNCTION dbo.tmp011_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO

IF COL_LENGTH('Configuracion', 'DVH') IS NULL
BEGIN
    BEGIN TRANSACTION;
    DECLARE @r INT;
    EXEC @r = sp_getapplock @Resource = N'DVH:Configuracion', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 THROW 50001, 'No se pudo obtener el bloqueo de integridad de Configuracion.', 1;

    IF EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Configuracion')
    BEGIN
        ROLLBACK;
        RAISERROR('Configuracion no tiene DVH pero si DVV: se modifico por fuera de la app. No se sella; revisar la verificacion de integridad.', 16, 1);
        RETURN;
    END

    ALTER TABLE Configuracion ADD
        Id  INT          IDENTITY(1,1) NOT NULL CONSTRAINT UQ_Configuracion_Id UNIQUE,
        DVH NVARCHAR(64) NULL;

    -- DVH generico: columnas en el orden de la tabla (Clave, Valor, FechaModificacion,
    -- ModificadoPor, Id), cada una seguida de '|'; fechas yyyyMMddHHmmssfff y NULL
    -- como vacio. Dinamico: las columnas nuevas no existen al compilar el lote.
    EXEC (N'UPDATE Configuracion SET DVH = dbo.tmp011_Sha(CONCAT(Clave, N''|'', Valor, N''|'',
              FORMAT(FechaModificacion, ''yyyyMMddHHmmssfff'', ''en-US''), N''|'', ModificadoPor, N''|'', Id, N''|''));');

    -- DVV encadenado: h0 = '' ; h_i = SHA-256(h_(i-1) + DVH_i) en orden de Id.
    EXEC (N'DECLARE @h NVARCHAR(64) = N'''', @d NVARCHAR(64);
            DECLARE filas CURSOR LOCAL FAST_FORWARD FOR SELECT DVH FROM Configuracion ORDER BY Id;
            OPEN filas; FETCH NEXT FROM filas INTO @d;
            WHILE @@FETCH_STATUS = 0 BEGIN SET @h = dbo.tmp011_Sha(@h + @d); FETCH NEXT FROM filas INTO @d; END
            CLOSE filas; DEALLOCATE filas;
            INSERT INTO DigitoVerificador (Tabla, DVV, FechaCalculo) VALUES (N''Configuracion'', N''v2:'' + @h, GETDATE());');

    COMMIT;
    PRINT 'Configuracion sellada: columnas Id y DVH, DVH de cada fila y DVV.';
END
ELSE
    PRINT 'Configuracion ya tenia DVH: sin cambios.';
GO

DROP FUNCTION IF EXISTS dbo.tmp011_Sha;
GO
PRINT '011 aplicado. Reiniciar la aplicacion.';
GO
SET NOEXEC OFF;
GO
