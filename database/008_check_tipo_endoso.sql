/*
================================================================================
  008 - CHECK de TipoEndoso en EndosoPoliza y PolizaVersion
================================================================================
  Correr una vez en cada base existente. Una base nueva ya lo trae: el DDL, el MASTER
  y el COMPLETO crean los dos CHECK. Idempotente: se puede correr mas de una vez.
    sqlcmd -S <servidor> -I -b -i 008_check_tipo_endoso.sql

  TipoEndoso guarda el nombre del enum TipoEndoso (Entity/Enumeraciones.cs). La base
  aceptaba cualquier texto, y un valor desconocido no se puede leer desde la app.
  Si se agrega un tipo de endoso al enum hay que actualizar estas dos listas.

  No modifica filas ni digitos verificadores. Si alguna fila ya tiene un valor
  desconocido, el ALTER TABLE falla y no cambia nada: es una fila adulterada y
  corresponde restaurar un backup, no corregirla a mano.
================================================================================
*/
USE CotizadorSeguros;
GO

SET XACT_ABORT ON;

IF OBJECT_ID('CK_EndosoPoliza_TipoEndoso', 'C') IS NULL
    ALTER TABLE EndosoPoliza WITH CHECK ADD CONSTRAINT CK_EndosoPoliza_TipoEndoso
        CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'));

IF OBJECT_ID('CK_PolizaVersion_TipoEndoso', 'C') IS NULL
    ALTER TABLE PolizaVersion WITH CHECK ADD CONSTRAINT CK_PolizaVersion_TipoEndoso
        CHECK (TipoEndoso IN ('Activar', 'Suspender', 'Cancelar', 'Renovar', 'CambiarCobertura', 'AltaVehiculo', 'BajaVehiculo'));
GO
