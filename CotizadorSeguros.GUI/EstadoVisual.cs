using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // D-01: unico lugar que decide como se ve cada estado. Devuelve las clases de la
    // etiqueta de estado de Site.css: "estado" (pastilla chica, sin cursor de mano ni
    // efecto al pasar el mouse) mas una variante por estado ("estado--vigente",
    // "estado--cancelada", ...). Los colores de cada variante estan en Site.css, con
    // contraste de al menos 4,5:1 en modo claro y oscuro (AccesibilidadTests).
    //
    // Ningun estado usa el bordo relleno: queda reservado para la accion principal.
    public static class EstadoVisual
    {
        public const string Base = "estado";

        private static string Clase(string variante) => Base + " " + Base + "--" + variante;

        // Para cualquier estado conocido; un valor desconocido se ve neutro.
        public static string Css(object estado)
        {
            switch (estado)
            {
                case EstadoCotizacion c: return Css(c);
                case EstadoPoliza p: return Css(p);
                case EstadoIncidencia i: return Css(i);
                case EstadoSiniestro n: return Css(n);
                case EstadoCuota q: return Css(q);
                case SeveridadBitacora s: return Css(s);
                case null: return Clase("neutro");
            }
            // Valores que llegan como texto (Eval sobre una columna de la base).
            var texto = Convert.ToString(estado);
            if (Enum.TryParse(texto, out EstadoIncidencia inc)) return Css(inc);
            if (Enum.TryParse(texto, out SeveridadBitacora sev)) return Css(sev);
            return Clase("neutro");
        }

        public static string Css(EstadoCotizacion estado)
        {
            switch (estado)
            {
                case EstadoCotizacion.Activa: return Clase("activa");
                case EstadoCotizacion.Convertida: return Clase("convertida");
                case EstadoCotizacion.Vencida: return Clase("vencida");
                case EstadoCotizacion.Cancelada: return Clase("cancelada");
                default: return Clase("neutro");
            }
        }

        public static string Css(EstadoPoliza estado)
        {
            switch (estado)
            {
                case EstadoPoliza.Vigente: return Clase("vigente");
                case EstadoPoliza.Renovada: return Clase("renovada");
                case EstadoPoliza.Suspendida: return Clase("suspendida");
                case EstadoPoliza.Vencida: return Clase("vencida");
                case EstadoPoliza.Cancelada: return Clase("cancelada");
                case EstadoPoliza.Anulada: return Clase("anulada");
                default: return Clase("neutro");
            }
        }

        public static string Css(EstadoIncidencia estado)
        {
            switch (estado)
            {
                case EstadoIncidencia.Abierta: return Clase("abierta");
                case EstadoIncidencia.EnAnalisis: return Clase("en-analisis");
                case EstadoIncidencia.Resuelta: return Clase("resuelta");
                case EstadoIncidencia.Cerrada: return Clase("cerrada");
                default: return Clase("neutro");
            }
        }

        // Una cuota vencida se debe: va en rojo, no en gris como una poliza vencida.
        public static string Css(EstadoCuota estado)
        {
            switch (estado)
            {
                case EstadoCuota.Pendiente: return Clase("pendiente");
                case EstadoCuota.Pagada: return Clase("pagado");
                case EstadoCuota.Vencida: return Clase("impaga");
                default: return Clase("neutro");
            }
        }

        public static string Css(EstadoSiniestro estado)
        {
            switch (estado)
            {
                case EstadoSiniestro.Denunciado: return Clase("denunciado");
                case EstadoSiniestro.EnEvaluacion: return Clase("en-evaluacion");
                case EstadoSiniestro.Aprobado: return Clase("aprobado");
                case EstadoSiniestro.Rechazado: return Clase("rechazado");
                case EstadoSiniestro.Pagado: return Clase("pagado");
                default: return Clase("neutro");
            }
        }

        public static string Css(SeveridadBitacora severidad)
        {
            switch (severidad)
            {
                case SeveridadBitacora.Warning: return Clase("advertencia");
                case SeveridadBitacora.Error: return Clase("error");
                case SeveridadBitacora.Critical: return Clase("critico");
                default: return Clase("info");
            }
        }

        // Registros que se activan y desactivan (idiomas, respuestas del asistente,
        // vehiculos de una poliza).
        public static string CssActivo(bool activo) => Clase(activo ? "activo" : "inactivo");

        // Usuario: activo, bloqueado por intentos (se levanta solo) o bloqueado a mano.
        public static string CssUsuario(bool bloqueado, bool bloqueoManual) =>
            Clase(!bloqueado ? "activo" : bloqueoManual ? "bloqueado" : "bloqueado-intentos");

        public static string CssIntentoLogin(bool exitoso) => Clase(exitoso ? "exitoso" : "fallido");

        public static string CssBloqueoIp(bool vigente) => Clase(vigente ? "bloqueado" : "vencido");

        // Marcas de una fila que no son un estado de negocio pero se leen igual
        // (version revertida, traduccion pendiente).
        public static string CssMarca(string variante) => Clase(variante);
    }
}
