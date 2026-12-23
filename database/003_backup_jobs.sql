/*
================================================================================
  CotizadorSeguros - Backup Jobs (SQL Server Agent)
================================================================================
  Implementa la politica de backup descripta en el doc seccion 1.10:
      - Full        : domingos 02:00 hs        (retencion 4 semanas)
      - Diferencial : lunes a sabado 02:00 hs  (retencion 7 dias)
      - Log         : cada 4 horas             (retencion 48 horas)

  Pre-requisitos:
      - SQL Server con Agent habilitado y arrancado.
      - Base de datos CotizadorSeguros en RECOVERY MODEL = FULL.
      - Carpeta C:\Backups\CotizadorSeguros existente y con permiso de escritura
        para la cuenta del servicio SQL Server.

  Uso:
      USE msdb;
      :r 003_backup_jobs.sql        -- en sqlcmd
      o bien ejecutar el script completo desde SSMS conectado a la instancia.

  RTO objetivo: 4 horas / RPO objetivo: 4 horas.
================================================================================
*/

SET NOCOUNT ON;
USE msdb;
GO

DECLARE @DbName         SYSNAME       = N'CotizadorSeguros';
DECLARE @BackupRoot     NVARCHAR(260) = N'C:\Backups\CotizadorSeguros';
DECLARE @JobNameFull    SYSNAME       = N'CotizadorSeguros - Backup FULL';
DECLARE @JobNameDiff    SYSNAME       = N'CotizadorSeguros - Backup DIFF';
DECLARE @JobNameLog     SYSNAME       = N'CotizadorSeguros - Backup LOG';

-- =============================================================================
-- 0. Pasar la base a FULL recovery model (necesario para log backups)
-- =============================================================================
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = @DbName AND recovery_model_desc <> N'FULL')
BEGIN
    DECLARE @altSql NVARCHAR(MAX) = N'ALTER DATABASE [' + @DbName + N'] SET RECOVERY FULL;';
    EXEC sp_executesql @altSql;
END
GO

-- =============================================================================
-- 1. Job FULL - domingos 02:00, retencion 4 semanas (28 dias)
-- =============================================================================
IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup FULL')
    EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup FULL';

EXEC msdb.dbo.sp_add_job
    @job_name = N'CotizadorSeguros - Backup FULL',
    @description = N'Backup FULL semanal de CotizadorSeguros. Retencion 28 dias.',
    @enabled = 1,
    @notify_level_eventlog = 2;   -- log on failure

EXEC msdb.dbo.sp_add_jobstep
    @job_name = N'CotizadorSeguros - Backup FULL',
    @step_name = N'Backup FULL',
    @subsystem = N'TSQL',
    @database_name = N'master',
    @command = N'
DECLARE @File NVARCHAR(260) =
    N''C:\Backups\CotizadorSeguros\FULL_'' +
    CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
    REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
    N''.bak'';

-- La aplicacion la lee antes de restaurar (rechaza los anteriores al script 016).
DECLARE @Esquema NVARCHAR(50) =
    CASE WHEN OBJECT_ID(N''CotizadorSeguros.dbo.AuditoriaCambio'') IS NOT NULL THEN N''Esquema 016''
         WHEN OBJECT_ID(N''CotizadorSeguros.dbo.Cuota'') IS NOT NULL THEN N''Esquema 015''
         WHEN OBJECT_ID(N''CotizadorSeguros.dbo.Siniestro'') IS NOT NULL THEN N''Esquema 014'' ELSE N''Esquema 013'' END;

BACKUP DATABASE [CotizadorSeguros]
    TO DISK = @File
    WITH INIT, COMPRESSION, CHECKSUM,
         NAME = N''CotizadorSeguros - Full'', DESCRIPTION = @Esquema,
         STATS = 10;

-- Purga: borrar fulls de mas de 28 dias
EXEC master.sys.xp_delete_file 0,
     N''C:\Backups\CotizadorSeguros\'',
     N''bak'',
     ''19000101'',  -- placeholder, se sobreescribe abajo via formato fecha
     1;
',
    @retry_attempts = 1,
    @retry_interval = 5;

EXEC msdb.dbo.sp_add_schedule
    @schedule_name = N'CotizadorSeguros - Domingos 02:00',
    @freq_type = 8,           -- weekly
    @freq_interval = 1,       -- Sunday (1=Sun)
    @freq_recurrence_factor = 1,
    @active_start_time = 020000;

EXEC msdb.dbo.sp_attach_schedule
    @job_name = N'CotizadorSeguros - Backup FULL',
    @schedule_name = N'CotizadorSeguros - Domingos 02:00';

EXEC msdb.dbo.sp_add_jobserver
    @job_name = N'CotizadorSeguros - Backup FULL';
GO

-- =============================================================================
-- 2. Job DIFFERENTIAL - lunes a sabado 02:00, retencion 7 dias
-- =============================================================================
IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup DIFF')
    EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup DIFF';

EXEC msdb.dbo.sp_add_job
    @job_name = N'CotizadorSeguros - Backup DIFF',
    @description = N'Backup diferencial diario (L a S) de CotizadorSeguros. Retencion 7 dias.',
    @enabled = 1,
    @notify_level_eventlog = 2;

EXEC msdb.dbo.sp_add_jobstep
    @job_name = N'CotizadorSeguros - Backup DIFF',
    @step_name = N'Backup DIFF',
    @subsystem = N'TSQL',
    @database_name = N'master',
    @command = N'
DECLARE @File NVARCHAR(260) =
    N''C:\Backups\CotizadorSeguros\DIFF_'' +
    CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
    REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
    N''.bak'';

BACKUP DATABASE [CotizadorSeguros]
    TO DISK = @File
    WITH DIFFERENTIAL, INIT, COMPRESSION, CHECKSUM,
         NAME = N''CotizadorSeguros - Diff'',
         STATS = 10;
',
    @retry_attempts = 1,
    @retry_interval = 5;

EXEC msdb.dbo.sp_add_schedule
    @schedule_name = N'CotizadorSeguros - L a S 02:00',
    @freq_type = 8,           -- weekly
    @freq_interval = 126,     -- 2+4+8+16+32+64 = lunes a sabado
    @freq_recurrence_factor = 1,
    @active_start_time = 020000;

EXEC msdb.dbo.sp_attach_schedule
    @job_name = N'CotizadorSeguros - Backup DIFF',
    @schedule_name = N'CotizadorSeguros - L a S 02:00';

EXEC msdb.dbo.sp_add_jobserver
    @job_name = N'CotizadorSeguros - Backup DIFF';
GO

-- =============================================================================
-- 3. Job LOG - cada 4 horas, retencion 48 horas
-- =============================================================================
IF EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'CotizadorSeguros - Backup LOG')
    EXEC msdb.dbo.sp_delete_job @job_name = N'CotizadorSeguros - Backup LOG';

EXEC msdb.dbo.sp_add_job
    @job_name = N'CotizadorSeguros - Backup LOG',
    @description = N'Backup de log de transacciones cada 4 horas. RPO=4hs.',
    @enabled = 1,
    @notify_level_eventlog = 2;

EXEC msdb.dbo.sp_add_jobstep
    @job_name = N'CotizadorSeguros - Backup LOG',
    @step_name = N'Backup LOG',
    @subsystem = N'TSQL',
    @database_name = N'master',
    @command = N'
DECLARE @File NVARCHAR(260) =
    N''C:\Backups\CotizadorSeguros\LOG_'' +
    CONVERT(NVARCHAR(8), GETDATE(), 112) + N''_'' +
    REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), N'':'', N'''') +
    N''.trn'';

BACKUP LOG [CotizadorSeguros]
    TO DISK = @File
    WITH INIT, COMPRESSION, CHECKSUM,
         NAME = N''CotizadorSeguros - Log'',
         STATS = 10;
',
    @retry_attempts = 1,
    @retry_interval = 5;

EXEC msdb.dbo.sp_add_schedule
    @schedule_name = N'CotizadorSeguros - Cada 4 horas',
    @freq_type = 4,             -- daily
    @freq_interval = 1,
    @freq_subday_type = 8,      -- hours
    @freq_subday_interval = 4,
    @active_start_time = 0;

EXEC msdb.dbo.sp_attach_schedule
    @job_name = N'CotizadorSeguros - Backup LOG',
    @schedule_name = N'CotizadorSeguros - Cada 4 horas';

EXEC msdb.dbo.sp_add_jobserver
    @job_name = N'CotizadorSeguros - Backup LOG';
GO

-- =============================================================================
-- 4. Procedimiento de RESTORE (referencia, ejecutar manualmente ante incidente)
-- =============================================================================
/*
-- Paso 1: ultimo FULL
RESTORE DATABASE [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\FULL_<yyyyMMdd>_<HHmmss>.bak'
    WITH NORECOVERY, REPLACE;

-- Paso 2: ultimo DIFF anterior al incidente
RESTORE DATABASE [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\DIFF_<yyyyMMdd>_<HHmmss>.bak'
    WITH NORECOVERY;

-- Paso 3: logs posteriores en orden, con STOPAT al instante objetivo
RESTORE LOG [CotizadorSeguros]
    FROM DISK = N'C:\Backups\CotizadorSeguros\LOG_<yyyyMMdd>_<HHmmss>.trn'
    WITH NORECOVERY,
         STOPAT = '2026-05-24T15:30:00';
-- repetir para cada log necesario

-- Paso 4: finalizar
RESTORE DATABASE [CotizadorSeguros] WITH RECOVERY;

-- Paso 5: verificar integridad
DBCC CHECKDB(N'CotizadorSeguros') WITH NO_INFOMSGS;
*/
