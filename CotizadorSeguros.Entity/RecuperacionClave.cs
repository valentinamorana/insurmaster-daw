using System;

namespace CotizadorSeguros.Entity
{
    // Pedido de recuperacion de contrasena (RF-07). Del token solo se guarda el hash:
    // quien lea la tabla no puede usar los links pendientes.
    public class RecuperacionClave
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public bool Usado { get; set; }
        public DateTime? FechaUso { get; set; }

        public bool VigenteEn(DateTime ahora) => !Usado && ahora < FechaExpiracion;
    }

    // Un correo saliente (texto plano).
    public class MensajeCorreo
    {
        public string Para { get; set; }
        public string Asunto { get; set; }
        public string Cuerpo { get; set; }
    }
}
