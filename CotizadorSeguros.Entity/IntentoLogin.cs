using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Resultado de un intento de inicio de sesion (RF-02). Se persiste por nombre en
    // IntentoLogin.Motivo; si se agrega un valor hay que sumarlo al CHECK de la tabla
    // (CotizadorSeguros_DDL.sql y 009).
    public enum MotivoIntentoLogin
    {
        CredencialesVacias,
        UsuarioInexistente,
        UsuarioInactivo,
        UsuarioBloqueado,
        ContrasenaIncorrecta,    // con el numero de intento en NumeroIntento
        FilaAlterada,            // el DVH del usuario no coincide
        IntegridadComprometida,  // la base tiene diferencias y no es webmaster
        IpBloqueada,             // RF-03: la IP esta bloqueada por actividad sospechosa
        CodigoDobleFactorIncorrecto, // M-02: contrasena correcta, codigo del segundo paso incorrecto
        Exitoso
    }

    public class IntentoLogin
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
        // Lo que se escribio en el campo usuario (cifrado en la base). Puede no ser un
        // usuario: un nombre inexistente o un intento de inyeccion.
        public string NombreIngresado { get; set; }
        public int? UsuarioId { get; set; }
        // Nombre real del usuario (de Usuario, al listar).
        public string NombreUsuario { get; set; }
        public bool Exitoso { get; set; }
        public MotivoIntentoLogin Motivo { get; set; }
        public int? NumeroIntento { get; set; }
        public string Ip { get; set; }
    }

    // Criterios de la consulta de intentos. Viaja GUI -> BO -> DAL como FiltroBitacora.
    public class FiltroIntentoLogin
    {
        public int? UsuarioId { get; set; }
        public bool? Exitoso { get; set; }
        public MotivoIntentoLogin? Motivo { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }   // exclusivo
        public int Pagina { get; set; } = 1;
        public int TamanioPagina { get; set; } = 50;
    }

    public class ResultadoIntentosLogin
    {
        public List<IntentoLogin> Intentos { get; set; } = new List<IntentoLogin>();
        public int Total { get; set; }
    }

    // Totales del periodo por usuario. Los intentos con un nombre que no es de ningun
    // usuario se agrupan por el nombre ingresado (UsuarioId vacio).
    public class TotalIntentosUsuario
    {
        public int? UsuarioId { get; set; }
        public string Usuario { get; set; }
        public int Total { get; set; }
        public int Exitosos { get; set; }
        public int Fallidos { get; set; }
        public DateTime UltimoIntento { get; set; }
    }
}
