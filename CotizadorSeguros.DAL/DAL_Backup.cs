using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Backup : BaseDAL
    {
        // BACKUP DATABASE no acepta variable en TO DISK: el path se arma como literal.
        //  - No se usa QUOTENAME para el path: devuelve NULL si el texto supera 128
        //    caracteres, la sentencia entera quedaba NULL y sp_executesql no hacia
        //    nada... pero la pantalla informaba "Backup OK". Se escapa la comilla a
        //    mano y, si aun asi la sentencia quedara NULL, se corta con error.
        //  - COMPRESSION solo si la edicion lo soporta: en Express (EngineEdition 4,
        //    tambien LocalDB) el BACKUP ... WITH COMPRESSION falla siempre.
        //  - COPY_ONLY: los FULL de la app (manual, al iniciar sesion y el programado)
        //    son copias sueltas. Sin COPY_ONLY cada uno pasaba a ser la base diferencial
        //    de la base de datos, y los DIFFERENTIAL de los jobs del SQL Agent
        //    (database/003_backup_jobs.sql) quedaban atados a un .bak de la app que
        //    rota o se borra: la cadena FULL del domingo + DIFF dejaba de restaurarse.
        //    Un COPY_ONLY sigue siendo type 'D' en msdb (con is_copy_only = 1) y se
        //    restaura solo con RECOVERY, asi que Listar y EsBackupFullValido lo aceptan.
        public void EjecutarBackupFull(string ruta, string baseDatos = "CotizadorSeguros")
        {
            // Version del esquema: el restore la lee del archivo (DAL_Restore.EsquemaDelBackup).
            var sql = @"
                DECLARE @Esquema NVARCHAR(50) = N'" + PrefijoEsquema + @"' +
                    CASE WHEN OBJECT_ID(N'dbo." + TablaEsquemaActual + @"') IS NOT NULL THEN N'" + EsquemaActual + @"'
                         WHEN OBJECT_ID(N'dbo.Cuota') IS NOT NULL THEN N'015'
                         WHEN OBJECT_ID(N'dbo.Siniestro') IS NOT NULL THEN N'014' ELSE N'013' END;
                DECLARE @opciones NVARCHAR(100) = N'COPY_ONLY, INIT, CHECKSUM';
                IF CAST(SERVERPROPERTY('EngineEdition') AS INT) <> 4 SET @opciones = @opciones + N', COMPRESSION';
                DECLARE @sqlDyn NVARCHAR(MAX) =
                    N'BACKUP DATABASE ' + QUOTENAME(@Db) +
                    N' TO DISK = N''' + REPLACE(@Path, '''', '''''') + N'''' +
                    N' WITH ' + @opciones + N', NAME = N''' + @Nombre + N''', DESCRIPTION = N''' + @Esquema + N''';';
                IF @sqlDyn IS NULL THROW 50001, 'No se pudo armar la sentencia de backup.', 1;
                EXEC sp_executesql @sqlDyn;";
            Escribir(sql, new[]
            {
                Parametro("@Path", ruta),
                Parametro("@Db", baseDatos),
                Parametro("@Nombre", NombreBackupManual)
            });
        }

        // ---- Exclusion entre procesos para los backups automaticos ----
        // El "uno por vez" en memoria (Interlocked en BackupProgramado) no alcanza:
        // con web garden, un reciclado solapado de IIS o dos logins simultaneos hay
        // varios procesos/hilos, y dos podian escribir a la vez el mismo
        // auto_<dia>.bak (WITH INIT) o hacer dos backups seguidos. Se usa un applock
        // de SQL Server de SESION (no de transaccion: BACKUP no corre dentro de una)
        // sobre una conexion propia que queda abierta mientras dura la accion, con
        // timeout 0: si otro proceso lo tiene, no se espera, se saltea.
        // Devuelve false si el lock lo tenia otro (la accion no se ejecuto).
        public bool ConLockExclusivo(string recurso, Action accion)
        {
            using (var conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (var cmd = new SqlCommand(@"
                    DECLARE @r INT;
                    EXEC @r = sp_getapplock @Resource = @Recurso, @LockMode = 'Exclusive',
                                            @LockOwner = 'Session', @LockTimeout = 0;
                    SELECT @r;", conexion))
                {
                    cmd.Parameters.Add(new SqlParameter("@Recurso", SqlDbType.NVarChar, 255) { Value = recurso });
                    if (Convert.ToInt32(cmd.ExecuteScalar()) < 0) return false;
                }
                try
                {
                    accion();
                }
                finally
                {
                    // Al cerrarse la conexion el lock de sesion se libera igual; se
                    // libera explicito para no depender del reset del pool.
                    try
                    {
                        using (var cmd = new SqlCommand(
                            "EXEC sp_releaseapplock @Resource = @Recurso, @LockOwner = 'Session';", conexion))
                        {
                            cmd.Parameters.Add(new SqlParameter("@Recurso", SqlDbType.NVarChar, 255) { Value = recurso });
                            cmd.ExecuteNonQuery();
                        }
                    }
                    catch (SqlException) { /* best-effort: el Dispose de la conexion lo libera */ }
                }
                return true;
            }
        }

        // Nombres con los que el sistema marca sus backups: el manual del webmaster y
        // el FULL de los jobs (database/003_backup_jobs.sql). Solo esos se ofrecen
        // para restaurar. Un backup de la misma base hecho por fuera (por ejemplo una
        // copia de una version vieja del esquema) aparecia en la lista, y restaurarlo
        // dejaba la aplicacion sin las tablas ni las claves que necesita.
        internal const string NombreBackupManual = "Manual webmaster";
        internal const string NombreBackupJob = "CotizadorSeguros - Full";

        // Descripcion del backup: "Esquema 016". Es el ultimo script que agrego o cambio
        // tablas que la aplicacion necesita, y la tabla que lo identifica.
        public const string PrefijoEsquema = "Esquema ";
        public const string EsquemaActual = "016";
        public const string TablaEsquemaActual = "AuditoriaCambio";

        public List<BackupInfo> Listar(string baseDatos = "CotizadorSeguros")
        {
            // Una fila por archivo, la mas reciente: los backups automaticos rotan sobre
            // archivos fijos (auto_lunes.bak...) con INIT, y msdb sigue registrando los
            // backups pisados. Restaurar un archivo trae lo que tiene ahora (el ultimo
            // backup escrito en el), que es lo que muestra esta fila.
            var sql = @"
                SELECT TOP 50 Path, Fecha, Tamanio, Tipo, UsuarioSql
                FROM (
                    SELECT
                        bmf.physical_device_name AS Path,
                        bs.backup_finish_date    AS Fecha,
                        bs.backup_size           AS Tamanio,
                        bs.type                  AS Tipo,
                        bs.user_name             AS UsuarioSql,
                        ROW_NUMBER() OVER (PARTITION BY bmf.physical_device_name
                                           ORDER BY bs.backup_finish_date DESC) AS Orden
                    FROM msdb.dbo.backupset bs
                    JOIN msdb.dbo.backupmediafamily bmf
                        ON bs.media_set_id = bmf.media_set_id
                    WHERE bs.database_name = @Db
                      AND bs.name IN (@Manual, @Job)
                ) b
                WHERE Orden = 1
                ORDER BY Fecha DESC";
            var tabla = Leer(sql, new[]
            {
                Parametro("@Db", baseDatos),
                Parametro("@Manual", NombreBackupManual),
                Parametro("@Job", NombreBackupJob)
            });
            var lista = new List<BackupInfo>();
            foreach (DataRow r in tabla.Rows)
            {
                lista.Add(new BackupInfo
                {
                    Ruta = r["Path"].ToString(),
                    FechaBackup = Convert.ToDateTime(r["Fecha"]),
                    Tamanio = r["Tamanio"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Tamanio"]),
                    Tipo = r["Tipo"].ToString(),
                    UsuarioSql = r["UsuarioSql"] == DBNull.Value ? null : r["UsuarioSql"].ToString()
                });
            }
            return lista;
        }

        public string ObtenerDirectorioDefault()
        {
            var sql = "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(260)) AS Path";
            var tabla = Leer(sql);
            return tabla.Rows.Count == 0 || tabla.Rows[0]["Path"] == DBNull.Value
                ? null : tabla.Rows[0]["Path"].ToString();
        }
    }
}
