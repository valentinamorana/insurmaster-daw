/*
================================================================================
  007 - Usuario propio de la app (sin sa), rotacion de la clave maestra y snapshot
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE. Se corre con un administrador (sa),
  una sola vez por servidor. Idempotente. Ninguna contrasena esta en el script:

    sqlcmd -S <servidor> -U sa -P "<sa>" -C -I ^
           -v APP_PASSWORD="<contrasena de insurmaster_app>" ^
              DMK_PASSWORD="<contrasena nueva de la master key>" ^
           -i 007_usuario_app_y_claves.sql

  Que hace:
    1. Crea el login insurmaster_app con permisos minimos para lo que hace la app:
       - db_owner en CotizadorSeguros: ABM, migraciones de esquema al arrancar,
         BACKUP, y uso del certificado (cifrado y DniHash);
       - rol de servidor dbcreator: RESTORE desde la pantalla del webmaster;
       - lectura del historial de backups en msdb.
       NO es sysadmin, pero dbcreator le permite crear, modificar, borrar y
       restaurar otras bases del servidor (hace falta para el RESTORE): conviene
       una instancia de SQL Server dedicada a esta app.
       Ojo: un backup tomado ANTES de crear este usuario no lo trae adentro; si se
       restaura, la app pierde el acceso a la base (hay que volver a crear el usuario
       con sa). Los backups anteriores al 006 tampoco son compatibles con esta version.
    2. Cambia la contrasena de la Database Master Key (la anterior quedo escrita en el
       historial del repo). REGENERATE re-cifra con una master key nueva todo lo que
       ella protege; el certificado y la clave AES no cambian, asi que los datos
       cifrados y los DniHash siguen valiendo. La SMK la sigue abriendo sola.
    3. Habilita ALLOW_SNAPSHOT_ISOLATION: la verificacion de integridad lee sin
       bloquear a las escrituras.

  Despues: cargar la cadena de conexion de insurmaster_app en el secret INSURMASTER_DB
  del repo, deployar, y recien ahi cambiar la contrasena de sa.
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1. Usuario de la app ---------------------------------------------------------
USE master;
IF SUSER_ID('insurmaster_app') IS NULL
    CREATE LOGIN insurmaster_app WITH PASSWORD = '$(APP_PASSWORD)',
        CHECK_POLICY = ON, DEFAULT_DATABASE = CotizadorSeguros;
ELSE
    ALTER LOGIN insurmaster_app WITH PASSWORD = '$(APP_PASSWORD)';
ALTER SERVER ROLE dbcreator ADD MEMBER insurmaster_app;
GO

USE CotizadorSeguros;
IF USER_ID('insurmaster_app') IS NULL
    CREATE USER insurmaster_app FOR LOGIN insurmaster_app;
ALTER ROLE db_owner ADD MEMBER insurmaster_app;
GO

USE msdb;
IF USER_ID('insurmaster_app') IS NULL
    CREATE USER insurmaster_app FOR LOGIN insurmaster_app;
GRANT SELECT ON dbo.backupset TO insurmaster_app;
GRANT SELECT ON dbo.backupmediafamily TO insurmaster_app;
GO

-- 2. Contrasena nueva de la master key -----------------------------------------
USE CotizadorSeguros;
ALTER MASTER KEY REGENERATE WITH ENCRYPTION BY PASSWORD = '$(DMK_PASSWORD)';
GO

-- 3. Snapshot para la verificacion de integridad -------------------------------
USE master;
ALTER DATABASE CotizadorSeguros SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

PRINT '007 aplicado: usuario insurmaster_app, master key rotada, snapshot habilitado.';
GO
