using System;

namespace CotizadorSeguros.Entity
{
    public class BackupInfo
    {
        public string Path { get; set; }
        public DateTime FechaBackup { get; set; }
        public decimal Tamanio { get; set; }   // bytes
        public string Tipo { get; set; }       // D / I / L
        public string UsuarioSql { get; set; }

        public string TipoLabel
        {
            get
            {
                if (Tipo == "D") return "Full";
                if (Tipo == "I") return "Diferencial";
                if (Tipo == "L") return "Log";
                return Tipo ?? "?";
            }
        }

        public string TamanioFormat =>
            ((double)Tamanio / 1024 / 1024).ToString("N1") + " MB";

        public bool EsFull => Tipo == "D";
    }
}
