using System;

namespace CotizadorSeguros.Entity
{
    public class BackupInfo
    {
        public string Ruta { get; set; }
        public DateTime FechaBackup { get; set; }
        public decimal Tamanio { get; set; }   // bytes
        public string Tipo { get; set; }       // D / I / L
        public string UsuarioSql { get; set; }

        public string TamanioFormateado =>
            ((double)Tamanio / 1024 / 1024).ToString("N1") + " MB";

        public bool EsCompleto => Tipo == "D";
    }
}
