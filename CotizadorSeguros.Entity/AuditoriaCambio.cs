using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Un campo que cambio en una modificacion (M-05).
    public class AuditoriaCambio
    {
        public int Id { get; set; }
        public string Tabla { get; set; }
        public int RegistroId { get; set; }
        // Nombre de la columna; en Configuracion, la clave del parametro.
        public string Campo { get; set; }
        public string ValorAnterior { get; set; }
        public string ValorNuevo { get; set; }
        public int? UsuarioId { get; set; }          // null: lo hizo el sistema
        public string NombreUsuario { get; set; }
        public DateTime Fecha { get; set; }
    }

    public class FiltroCambios
    {
        public string Tabla { get; set; }
        public int? UsuarioId { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }         // incluido
        public int Pagina { get; set; } = 1;
        public int TamanioPagina { get; set; } = 50;
    }

    public class ResultadoCambios
    {
        public List<AuditoriaCambio> Cambios { get; set; } = new List<AuditoriaCambio>();
        public int Total { get; set; }
    }
}
