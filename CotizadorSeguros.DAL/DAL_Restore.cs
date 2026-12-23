using System;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    public class DAL_Restore : BaseDAL
    {
        // No se puede restaurar una BD a la que se esta conectado: el RESTORE corre
        // sobre una conexion a 'master' derivada de la cadena de la app, con acceso
        // exclusivo (SINGLE_USER) y timeout largo. RESTORE no acepta variable en FROM
        // DISK, asi que el nombre de la BD se interpola con QUOTENAME via sp_executesql
        // y el path va como parametro.
        public void RestaurarFull(string path, string database = "CotizadorSeguros")
        {
            var cadenaMaster = new SqlConnectionStringBuilder(CadenaConexion)
            {
                InitialCatalog = "master"
            }.ConnectionString;

            using (var conexion = new SqlConnection(cadenaMaster))
            {
                conexion.Open();
                try
                {
                    EjecutarExclusivo(conexion,
                        // Mismo cuidado que en el backup: QUOTENAME sobre un path de mas de
                        // 128 caracteres da NULL y el restore "terminaba bien" sin restaurar.
                        @"DECLARE @sqlDyn NVARCHAR(MAX) =
                            N'ALTER DATABASE ' + QUOTENAME(@Db) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE;' +
                            N'RESTORE DATABASE ' + QUOTENAME(@Db) + N' FROM DISK = N''' + REPLACE(@Path, '''', '''''') + N'''' +
                            N' WITH REPLACE, RECOVERY;' +
                            N'ALTER DATABASE ' + QUOTENAME(@Db) + N' SET MULTI_USER;';
                          IF @sqlDyn IS NULL THROW 50002, 'No se pudo armar la sentencia de restore.', 1;
                          EXEC sp_executesql @sqlDyn;",
                        database, path);
                }
                catch
                {
                    // Si el restore fallo a mitad, no dejar la BD en SINGLE_USER.
                    try
                    {
                        EjecutarExclusivo(conexion,
                            @"DECLARE @sqlDyn NVARCHAR(400) =
                                N'ALTER DATABASE ' + QUOTENAME(@Db) + N' SET MULTI_USER;';
                              EXEC sp_executesql @sqlDyn;",
                            database, null);
                    }
                    catch { /* best-effort; se re-lanza el error original */ }
                    throw;
                }
            }

            // El ROLLBACK IMMEDIATE mato las conexiones del pool de la app a esta BD;
            // descartarlas para que no se reusen rotas.
            SqlConnection.ClearAllPools();
        }

        // Verifica que el path corresponda a un backup Full (type = 'D') conocido de
        // esta BD en el historial de msdb. Evita restaurar un Diff/Log suelto o una
        // ruta arbitraria. Usa el acceso normal de BaseDAL.
        public bool EsBackupFullValido(string path, string database = "CotizadorSeguros")
        {
            var sql = @"
                SELECT COUNT(1)
                FROM msdb.dbo.backupset bs
                JOIN msdb.dbo.backupmediafamily bmf ON bs.media_set_id = bmf.media_set_id
                WHERE bs.database_name = @Db
                  AND bs.type = 'D'
                  AND bs.name IN (@Manual, @Job)
                  AND bmf.physical_device_name = @Path";
            var resultado = EscribirEscalar(sql, new[]
            {
                Parametro("@Db", database),
                Parametro("@Path", path),
                Parametro("@Manual", DAL_Backup.NombreBackupManual),
                Parametro("@Job", DAL_Backup.NombreBackupJob)
            });
            return resultado != null && resultado != DBNull.Value && Convert.ToInt32(resultado) > 0;
        }

        // Version del esquema con la que se hizo el backup, leida del archivo: "015", una
        // anterior, o null si no se puede saber. Se decide antes de restaurar: despues, la
        // base anterior ya no esta. Un backup sin la descripcion (hecho por un job que no se
        // volvio a crear) cuenta como actual solo si es posterior a la tabla del ultimo script.
        internal const string EsquemaViejo = "0";
        public string EsquemaDelBackup(string path)
        {
            // FROM DISK acepta una variable en HEADERONLY. Los backups propios van WITH INIT:
            // un solo conjunto por archivo; si hubiera mas, el RESTORE toma el primero.
            var t = Leer("RESTORE HEADERONLY FROM DISK = @Path", new[] { Parametro("@Path", path, SqlDbType.NVarChar, 260) });
            if (t.Rows.Count == 0) return null;
            var descripcion = t.Rows[0]["BackupDescription"] as string;
            if (descripcion != null && descripcion.StartsWith(DAL_Backup.PrefijoEsquema, StringComparison.Ordinal))
                return descripcion.Substring(DAL_Backup.PrefijoEsquema.Length).Trim();

            var creada = EscribirEscalar("SELECT create_date FROM sys.tables WHERE object_id = OBJECT_ID(N'dbo." + DAL_Backup.TablaEsquemaActual + "')");
            if (creada == null || creada == DBNull.Value) return null;
            return Convert.ToDateTime(t.Rows[0]["BackupStartDate"]) >= (DateTime)creada ? DAL_Backup.EsquemaActual : EsquemaViejo;
        }

        private static void EjecutarExclusivo(SqlConnection conexion, string sql,
                                              string database, string path)
        {
            using (var cmd = new SqlCommand(sql, conexion) { CommandType = CommandType.Text })
            {
                cmd.CommandTimeout = 0; // restore puede tardar mucho mas que los 30s default
                cmd.Parameters.Add(new SqlParameter("@Db", SqlDbType.NVarChar, 128) { Value = database });
                cmd.Parameters.Add(new SqlParameter("@Path", SqlDbType.NVarChar, 260)
                {
                    Value = (object)path ?? DBNull.Value
                });
                cmd.ExecuteNonQuery();
            }
        }
    }
}
