using System;
using System.Collections.Generic;
using System.Linq;

namespace CotizadorSeguros.Entity
{
    // Criterios de busqueda de la bitacora. Vive en Entity (y no en la DAL) porque
    // lo arma la GUI y viaja GUI -> BO -> DAL: si estuviera en la DAL, la GUI
    // tendria que referenciar la capa de datos solo para armar un filtro.
    public class FiltroBitacora
    {
        // Columnas por las que la grilla puede ordenar. Es la lista cerrada que
        // comparten la GUI (para ignorar ordenes invalidos) y la DAL (que traduce
        // cada nombre a su expresion SQL; nunca concatena lo que llega de la grilla).
        // Descripcion e IP van cifradas en la base y por eso no se ofrecen.
        public static readonly IReadOnlyList<string> ColumnasOrdenables =
            new[] { "Id", "Fecha", "Severidad", "TipoEvento", "Modulo", "NombreUsuario" };

        public static bool EsOrdenable(string columna) =>
            !string.IsNullOrEmpty(columna)
            && ColumnasOrdenables.Contains(columna, StringComparer.OrdinalIgnoreCase);

        public int? UsuarioId { get; set; }
        public string Modulo { get; set; }
        public TipoEventoBitacora? TipoEvento { get; set; }
        public SeveridadBitacora? Severidad { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanioPagina { get; set; } = 50;
        // Columna por la que se ordena (ver ColumnasOrdenables); por defecto
        // la fecha, del mas nuevo al mas viejo.
        public string OrdenarPor { get; set; } = "Fecha";
        public bool Ascendente { get; set; }
    }

    // Una pagina de eventos mas el total (para que la grilla arme el paginador).
    public class ResultadoBitacora
    {
        public List<EventoBitacora> Eventos { get; set; } = new List<EventoBitacora>();
        public int TotalRegistros { get; set; }
    }
}
