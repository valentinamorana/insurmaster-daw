using System;
using System.Collections.Generic;
using System.IO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Backup
    {
        private readonly DAL_Backup _dal = new DAL_Backup();

        public string HacerBackupFull(string directorio)
        {
            if (string.IsNullOrWhiteSpace(directorio))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_DIRECTORIO"));
            // Una ruta de red (\equipo\carpeta) sacaria la base entera del servidor
            // y expondria la cuenta de SQL Server al equipo de destino.
            if (directorio.TrimStart().StartsWith(@"\\") || directorio.TrimStart().StartsWith("//"))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_SOLO_LOCAL"));

            var nombre = $"manual_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
            var separador = directorio.Contains("/") ? "/" : "\\";
            var pathCompleto = directorio.TrimEnd('\\', '/') + separador + nombre;

            // Limite de ruta de Windows (y del historial de backups de msdb).
            if (pathCompleto.Length > 259)
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_RUTA_LARGA"));

            try { _dal.EjecutarBackupFull(pathCompleto); }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // El motivo real (carpeta inexistente, sin permisos de la cuenta de
                // SQL Server) es lo unico que le sirve al webmaster para resolverlo;
                // antes veia "error inesperado".
                System.Diagnostics.Trace.TraceError("[Backup] " + ex.Message);
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_FALLO", MotivoLegible(ex)));
            }

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                $"Backup manual ejecutado por webmaster en {pathCompleto}",
                SeveridadBitacora.Info);

            return pathCompleto;
        }

        // Error 3201: no se puede abrir el dispositivo (carpeta inexistente o sin
        // permiso de escritura para la cuenta de servicio de SQL Server).
        private static string MotivoLegible(System.Data.SqlClient.SqlException ex)
        {
            foreach (System.Data.SqlClient.SqlError e in ex.Errors)
                if (e.Number == 3201) return Textos.T("ERR_BACKUP_CARPETA");
            return Textos.T("ERR_BACKUP_MOTOR", ex.Number);
        }

        public List<BackupInfo> Listar() => _dal.Listar();

        public string ObtenerDirectorioDefault() => _dal.ObtenerDirectorioDefault();
    }
}
