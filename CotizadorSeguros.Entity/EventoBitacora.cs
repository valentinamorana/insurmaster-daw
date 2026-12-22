using System;

namespace CotizadorSeguros.Entity
{
    public enum TipoEventoBitacora
    {
        LoginOk,
        LoginFail,
        Logout,
        Alta,
        Modificacion,
        Baja,
        Emision,
        Endoso,
        CambioPermiso,
        Sistema,
        ActividadSospechosa   // RF-03: IP bloqueada, posible inyeccion, login tras varios fallos
    }

    public enum SeveridadBitacora
    {
        Info,
        Warning,
        Error,
        Critical
    }

    public class EventoBitacora
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
        public int? UsuarioId { get; set; }
        public string NombreUsuario { get; set; }
        public TipoEventoBitacora TipoEvento { get; set; }
        public string Modulo { get; set; }
        public string Descripcion { get; set; }
        public SeveridadBitacora Severidad { get; set; } = SeveridadBitacora.Info;
        public string IpAddress { get; set; }
    }
}
