/*
================================================================================
  018 - Cambio de contrasena obligatorio (auditoria A-01)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 017 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 018_cambio_clave_obligatorio.sql
  Se puede correr con la app andando.

  Que hace: agrega a Usuario la columna DebeCambiarClave (0 en todas las filas).
  Con 1, la persona tiene que cambiar su contrasena en el proximo ingreso antes de
  usar el sistema. La pone en 1 la app cuando la contrasena la eligio otro: el alta
  de un usuario, el cambio desde el ABM de usuarios y los usuarios iniciales.

  No cambia el DVH de ninguna fila: DebeCambiarClave entra en el DVH solo cuando vale 1.
  No marca a los usuarios que ya existen: si sus contrasenas son las de la semilla,
  cambiarlas desde "Cambiar contrasena" o desde el ABM de usuarios.

  La app agrega la misma columna al arrancar y despues de un restore si falta
  (DAL_Usuario.AsegurarColumnaCambioClave), asi un backup anterior se sigue pudiendo
  restaurar.
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('AuditoriaCambio', 'U') IS NULL OR OBJECT_ID(N'dbo.CK_Poliza_EstadoPago', 'C') IS NULL
BEGIN
    RAISERROR('Falta el script 017 (o uno anterior): correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH('dbo.Usuario', 'DebeCambiarClave') IS NULL
BEGIN
    ALTER TABLE Usuario ADD DebeCambiarClave BIT NOT NULL CONSTRAINT DF_Usuario_DebeCambiarClave DEFAULT 0;
    PRINT 'Columna Usuario.DebeCambiarClave creada.';
END
GO

PRINT '018 aplicado: cambio de contrasena obligatorio.';
GO
SET NOEXEC OFF;
GO
