using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Backup : BaseDAL
    {
        // BACKUP DATABASE no acepta variable en TO DISK; QUOTENAME escapa el path.
        public void EjecutarBackupFull(string ruta, string baseDatos = "CotizadorSeguros")
        {
            var sql = @"
                DECLARE @sqlDyn NVARCHAR(2000) =
                    N'BACKUP DATABASE ' + QUOTENAME(@Db) +
                    N' TO DISK = N' + QUOTENAME(@Path, '''') +
                    N' WITH INIT, COMPRESSION, CHECKSUM, NAME = N''Manual webmaster'';';
                EXEC sp_executesql @sqlDyn;";
            Escribir(sql, new[]
            {
                Parametro("@Path", ruta),
                Parametro("@Db", baseDatos)
            });
        }

        public List<BackupInfo> Listar(string baseDatos = "CotizadorSeguros")
        {
            var sql = @"
                SELECT TOP 50
                    bmf.physical_device_name AS Path,
                    bs.backup_finish_date    AS Fecha,
                    bs.backup_size           AS Tamanio,
                    bs.type                  AS Tipo,
                    bs.user_name             AS UsuarioSql
                FROM msdb.dbo.backupset bs
                JOIN msdb.dbo.backupmediafamily bmf
                    ON bs.media_set_id = bmf.media_set_id
                WHERE bs.database_name = @Db
                ORDER BY bs.backup_finish_date DESC";
            var tabla = Leer(sql, new[] { Parametro("@Db", baseDatos) });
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
