/*
================================================================================
  017 - Restricciones CHECK de Poliza y Cotizacion (auditoria A-08 y A-19)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 016 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 017_checks_poliza.sql
  Se puede correr con la app andando: no crea tablas ni cambia datos.

  Que hace: agrega los CHECK que faltaban, asi la base rechaza un valor imposible
  cargado por SQL en vez de guardarlo (antes solo lo detectaba el DVH, despues).
    Cotizacion: Estado (1 a 4), VigenciaMeses > 0, montos no negativos y factor del
                cliente positivo.
    Poliza:     Estado (1 a 6), FormaPago, EstadoPago (PENDIENTE, AL_DIA, EN_MORA,
                PAGADA), Prima no negativa y FechaFin no anterior a FechaInicio.

  Si alguna fila no cumple una restriccion, el script la lista (tabla, Id y
  restriccion) y se detiene SIN CAMBIAR NADA. Hay que corregirla y volver a correrlo.

  La app crea las mismas restricciones al arrancar y despues de un restore si faltan
  (DAL_Poliza.AsegurarChecks), asi que un backup anterior a este script tambien las
  recupera. EstadoPago lo mantiene la app desde esta version: al primer arranque
  ajusta el de las polizas que ya tenian cuotas pagas (BO_Cuota.SincronizarEstadoPago).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('AuditoriaCambio', 'U') IS NULL OR OBJECT_ID('Cuota', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 016 (o uno anterior): correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

-- ---------------------------------------------------------------------------
-- 1. Filas que no cumplen: se listan y el script se detiene sin cambiar nada.
--    NOT (condicion) no elige las filas con NULL, igual que el CHECK las acepta.
-- ---------------------------------------------------------------------------
DECLARE @Incumplen TABLE (Tabla SYSNAME, Id INT, Restriccion SYSNAME);
INSERT INTO @Incumplen SELECT N'Cotizacion', Id, N'CK_Cotizacion_Estado' FROM Cotizacion WHERE NOT (Estado BETWEEN 1 AND 4);
INSERT INTO @Incumplen SELECT N'Cotizacion', Id, N'CK_Cotizacion_VigenciaMeses' FROM Cotizacion WHERE NOT (VigenciaMeses > 0);
INSERT INTO @Incumplen SELECT N'Cotizacion', Id, N'CK_Cotizacion_Montos' FROM Cotizacion
    WHERE NOT (PrimaBase >= 0 AND MontoDescuentos >= 0 AND PrimaFinal >= 0 AND FactorClienteTotal > 0);
INSERT INTO @Incumplen SELECT N'Poliza', Id, N'CK_Poliza_Estado' FROM Poliza WHERE NOT (Estado BETWEEN 1 AND 6);
INSERT INTO @Incumplen SELECT N'Poliza', Id, N'CK_Poliza_FormaPago' FROM Poliza
    WHERE NOT (FormaPago IN (N'CONTADO', N'MENSUAL', N'TRIMESTRAL', N'SEMESTRAL', N'ANUAL'));
INSERT INTO @Incumplen SELECT N'Poliza', Id, N'CK_Poliza_EstadoPago' FROM Poliza
    WHERE NOT (EstadoPago IN (N'PENDIENTE', N'AL_DIA', N'EN_MORA', N'PAGADA'));
INSERT INTO @Incumplen SELECT N'Poliza', Id, N'CK_Poliza_Prima' FROM Poliza WHERE NOT (Prima >= 0);
INSERT INTO @Incumplen SELECT N'Poliza', Id, N'CK_Poliza_Fechas' FROM Poliza WHERE NOT (FechaFin >= FechaInicio);

IF EXISTS (SELECT 1 FROM @Incumplen)
BEGIN
    -- El error va antes de la lista: un cliente que solo lee el primer resultado
    -- tambien lo ve. sqlcmd termina el lote, asi que la lista se muestra igual.
    RAISERROR('Hay filas que no cumplen las restricciones nuevas (la lista esta abajo). No se cambio nada: corregirlas y volver a correr el script.', 16, 1);
    SELECT Tabla, Id, Restriccion FROM @Incumplen ORDER BY Tabla, Id, Restriccion;
    SET NOEXEC ON;
END
GO

-- ---------------------------------------------------------------------------
-- 2. Restricciones (las mismas del DDL y de DAL_Poliza.Checks).
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.CK_Cotizacion_Estado', 'C') IS NULL
    ALTER TABLE Cotizacion ADD CONSTRAINT CK_Cotizacion_Estado CHECK (Estado BETWEEN 1 AND 4);
IF OBJECT_ID(N'dbo.CK_Cotizacion_VigenciaMeses', 'C') IS NULL
    ALTER TABLE Cotizacion ADD CONSTRAINT CK_Cotizacion_VigenciaMeses CHECK (VigenciaMeses > 0);
IF OBJECT_ID(N'dbo.CK_Cotizacion_Montos', 'C') IS NULL
    ALTER TABLE Cotizacion ADD CONSTRAINT CK_Cotizacion_Montos
        CHECK (PrimaBase >= 0 AND MontoDescuentos >= 0 AND PrimaFinal >= 0 AND FactorClienteTotal > 0);
IF OBJECT_ID(N'dbo.CK_Poliza_Estado', 'C') IS NULL
    ALTER TABLE Poliza ADD CONSTRAINT CK_Poliza_Estado CHECK (Estado BETWEEN 1 AND 6);
IF OBJECT_ID(N'dbo.CK_Poliza_FormaPago', 'C') IS NULL
    ALTER TABLE Poliza ADD CONSTRAINT CK_Poliza_FormaPago
        CHECK (FormaPago IN (N'CONTADO', N'MENSUAL', N'TRIMESTRAL', N'SEMESTRAL', N'ANUAL'));
IF OBJECT_ID(N'dbo.CK_Poliza_EstadoPago', 'C') IS NULL
    ALTER TABLE Poliza ADD CONSTRAINT CK_Poliza_EstadoPago
        CHECK (EstadoPago IN (N'PENDIENTE', N'AL_DIA', N'EN_MORA', N'PAGADA'));
IF OBJECT_ID(N'dbo.CK_Poliza_Prima', 'C') IS NULL
    ALTER TABLE Poliza ADD CONSTRAINT CK_Poliza_Prima CHECK (Prima >= 0);
IF OBJECT_ID(N'dbo.CK_Poliza_Fechas', 'C') IS NULL
    ALTER TABLE Poliza ADD CONSTRAINT CK_Poliza_Fechas CHECK (FechaFin >= FechaInicio);
GO

PRINT '017 aplicado: restricciones CHECK de Poliza y Cotizacion.';
GO
SET NOEXEC OFF;
GO
