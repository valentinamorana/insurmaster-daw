using System;

namespace CotizadorSeguros.Entity
{
    // Doble factor TOTP de un usuario (M-02). El secreto (Base32) se guarda cifrado.
    // UltimoPaso: el ultimo periodo de 30 s cuyo codigo se acepto; un codigo no se
    // puede usar dos veces.
    public class UsuarioDobleFactor
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Secreto { get; set; }
        public bool Confirmado { get; set; }
        public DateTime FechaAlta { get; set; }
        public DateTime? FechaConfirmacion { get; set; }
        public long? UltimoPaso { get; set; }
    }

    // Lo que se muestra para darlo de alta en la app del celular.
    public class DatosAltaDobleFactor
    {
        public string Secreto { get; set; }       // Base32; hasta confirmar lo guarda la sesion del servidor
        public string ClaveManual { get; set; }   // el secreto en grupos de 4, para cargarlo a mano
        public string UriOtpAuth { get; set; }    // otpauth://totp/... (va en el QR)
    }

    // Codigo de recuperacion de un solo uso: solo se guarda su hash.
    public class CodigoRecuperacion
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string CodigoHash { get; set; }
        public DateTime? UsadoEn { get; set; }
    }
}
