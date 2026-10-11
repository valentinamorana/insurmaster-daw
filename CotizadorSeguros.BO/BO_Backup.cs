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

            _dal.EjecutarBackupFull(pathCompleto);

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                $"Backup manual ejecutado por webmaster en {pathCompleto}",
                SeveridadBitacora.Info);

            return pathCompleto;
        }

        public List<BackupInfo> Listar() => _dal.Listar();

        public string ObtenerDirectorioDefault() => _dal.ObtenerDirectorioDefault();
    }
}
