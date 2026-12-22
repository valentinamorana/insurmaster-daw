using System;

namespace CotizadorSeguros.Entity
{
    // Por que se cerro una sesion (M-06).
    public enum MotivoCierreSesion
    {
        Logout,         // el usuario salio
        Vencimiento,    // paso el tiempo de inactividad (SESION_MINUTOS)
        Forzado,        // la cerro el webmaster o el propio usuario desde otra sesion
        Bloqueo,        // bloqueo manual de la cuenta (RF-01)
        CambioClave,    // cambio o restablecimiento de la contrasena (RF-07)
        Baja,           // baja del usuario
        Invalidada      // el usuario dejo de estar vigente (sello o integridad)
    }

    // Una sesion abierta (o ya cerrada) de un usuario (M-06). Del token de la cookie
    // IM_Auth solo se guarda su SHA-256: quien lea la tabla no puede usar la sesion.
    // La IP y el navegador van cifrados.
    public class SesionActiva
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string NombreUsuario { get; set; }
        public string Ip { get; set; }
        public string Navegador { get; set; }
        public DateTime Inicio { get; set; }
        public DateTime UltimoAcceso { get; set; }
        public DateTime? CerradaEn { get; set; }
        public int? CerradaPor { get; set; }
        public MotivoCierreSesion? MotivoCierre { get; set; }

        public bool Abierta => !CerradaEn.HasValue;
    }
}
