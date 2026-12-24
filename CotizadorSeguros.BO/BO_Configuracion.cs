using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Un valor de configuracion que el webmaster puede cambiar (RF-09).
    public sealed class ParametroConfiguracion
    {
        public string Clave { get; set; }
        public int PorDefecto { get; set; }
        public int Minimo { get; set; }
        public int Maximo { get; set; }
        public string ClaveUnidad { get; set; }   // CONFIG_UNIDAD_MINUTOS, CONFIG_UNIDAD_INTENTOS...
        public int Valor { get; set; }            // el vigente (o el por defecto)

        public string ClaveNombre => "CONFIG_" + Clave;
        public string ClaveAyuda => "CONFIG_" + Clave + "_AYUDA";
    }

    // Configuracion del sistema editable por el webmaster (RF-09): tiempo de sesion,
    // intentos antes del bloqueo, umbrales de actividad sospechosa (RF-03), vigencia
    // del link de recuperacion (RF-07), anios de siniestros que cuentan (M-01),
    // dias de mora (M-04) y alertas por correo (M-03).
    //  - Cada valor tiene un rango. Al guardar se rechaza lo que esta fuera de rango;
    //    al leer, un valor faltante, invalido o fuera de rango (por ejemplo, cambiado
    //    a mano en la base) usa el valor por defecto: nadie puede apagar el bloqueo
    //    poniendo 0 o 999999 en la tabla.
    //  - Cada cambio queda en la bitacora con el valor anterior y el nuevo.
    public static class BO_Configuracion
    {
        public const string Patente = CodigoPatente.Webmaster;
        public const string Modulo = "Configuracion";

        public const string ClaveSesionMinutos = "SESION_MINUTOS";
        public const string ClaveIntentosBloqueo = "LOGIN_INTENTOS_BLOQUEO";

        public const int SesionMinutosPorDefecto = 20;
        public const int IntentosBloqueoPorDefecto = 3;

        // En el orden en que se muestran.
        private static readonly ParametroConfiguracion[] Definiciones =
        {
            new ParametroConfiguracion { Clave = ClaveSesionMinutos, PorDefecto = SesionMinutosPorDefecto, Minimo = 5, Maximo = 240, ClaveUnidad = "CONFIG_UNIDAD_MINUTOS" },
            new ParametroConfiguracion { Clave = ClaveIntentosBloqueo, PorDefecto = IntentosBloqueoPorDefecto, Minimo = 2, Maximo = 10, ClaveUnidad = "CONFIG_UNIDAD_INTENTOS" },
            new ParametroConfiguracion { Clave = DetectorActividadSospechosa.ClaveFallosIp, PorDefecto = DetectorActividadSospechosa.FallosIpPorDefecto, Minimo = 2, Maximo = 1000, ClaveUnidad = "CONFIG_UNIDAD_INTENTOS" },
            new ParametroConfiguracion { Clave = DetectorActividadSospechosa.ClaveUsuariosIp, PorDefecto = DetectorActividadSospechosa.UsuariosIpPorDefecto, Minimo = 1, Maximo = 100, ClaveUnidad = "CONFIG_UNIDAD_USUARIOS" },
            new ParametroConfiguracion { Clave = DetectorActividadSospechosa.ClaveVentanaMinutos, PorDefecto = DetectorActividadSospechosa.VentanaMinutosPorDefecto, Minimo = 1, Maximo = 1440, ClaveUnidad = "CONFIG_UNIDAD_MINUTOS" },
            new ParametroConfiguracion { Clave = DetectorActividadSospechosa.ClaveBloqueoMinutos, PorDefecto = DetectorActividadSospechosa.BloqueoMinutosPorDefecto, Minimo = 1, Maximo = 10080, ClaveUnidad = "CONFIG_UNIDAD_MINUTOS" },
            new ParametroConfiguracion { Clave = BO_RecuperacionClave.ClaveMinutos, PorDefecto = BO_RecuperacionClave.MinutosPorDefecto, Minimo = BO_RecuperacionClave.MinutosMinimo, Maximo = BO_RecuperacionClave.MinutosMaximo, ClaveUnidad = "CONFIG_UNIDAD_MINUTOS" },
            new ParametroConfiguracion { Clave = BO_Siniestro.ClaveAnios, PorDefecto = BO_Siniestro.AniosPorDefecto, Minimo = BO_Siniestro.AniosMinimo, Maximo = BO_Siniestro.AniosMaximo, ClaveUnidad = "CONFIG_UNIDAD_ANIOS" },
            new ParametroConfiguracion { Clave = BO_Cuota.ClaveDiasMora, PorDefecto = BO_Cuota.DiasMoraPorDefecto, Minimo = BO_Cuota.DiasMoraMinimo, Maximo = BO_Cuota.DiasMoraMaximo, ClaveUnidad = "CONFIG_UNIDAD_DIAS" },
            new ParametroConfiguracion { Clave = AlertaIncidencia.ClaveActivadas, PorDefecto = 1, Minimo = 0, Maximo = 1, ClaveUnidad = "CONFIG_UNIDAD_SI_NO" },
        };

        private static readonly DAL_Configuracion _dal = new DAL_Configuracion();

        public static IEnumerable<string> Claves => Definiciones.Select(d => d.Clave);

        private static ParametroConfiguracion Definicion(string clave) =>
            Definiciones.FirstOrDefault(d => d.Clave == clave)
            ?? throw new ArgumentException("Clave de configuración desconocida: " + clave, nameof(clave));

        // ---- Lectura (la usa el sistema; no exige permisos) ----

        public static int Entero(string clave)
        {
            var d = Definicion(clave);
            try
            {
                return int.TryParse(_dal.Obtener(clave), out var v) && v >= d.Minimo && v <= d.Maximo ? v : d.PorDefecto;
            }
            catch (SqlException) { return d.PorDefecto; }
        }

        public static int SesionMinutos => Entero(ClaveSesionMinutos);
        public static int IntentosBloqueo => Entero(ClaveIntentosBloqueo);

        // ---- Pantalla del webmaster ----

        public static List<ParametroConfiguracion> Listar()
        {
            BO_Usuario.ExigirPatente(Patente);
            return Definiciones.Select(d => new ParametroConfiguracion
            {
                Clave = d.Clave, PorDefecto = d.PorDefecto, Minimo = d.Minimo, Maximo = d.Maximo,
                ClaveUnidad = d.ClaveUnidad, Valor = Entero(d.Clave)
            }).ToList();
        }

        // Valida todo antes de guardar nada: o se guardan todos los cambios o ninguno
        // (un valor fuera de rango no deja la configuracion a medias). Devuelve las
        // claves que cambiaron.
        public static List<string> Guardar(IDictionary<string, string> valores)
        {
            BO_Usuario.ExigirWebmasterConfiable("configuración del sistema");
            if (valores == null) throw new ArgumentNullException(nameof(valores));

            var nuevos = new List<KeyValuePair<ParametroConfiguracion, int>>();
            foreach (var kv in valores)
            {
                var d = Definiciones.FirstOrDefault(x => x.Clave == kv.Key)
                        ?? throw new ExcepcionNegocio(Textos.T("ERR_CONFIG_CLAVE"));
                if (!int.TryParse((kv.Value ?? "").Trim(), System.Globalization.NumberStyles.None,
                                  System.Globalization.CultureInfo.InvariantCulture, out var v)
                    || v < d.Minimo || v > d.Maximo)
                    throw new ExcepcionNegocio(Textos.T("ERR_CONFIG_RANGO", Textos.T(d.ClaveNombre), d.Minimo, d.Maximo));
                nuevos.Add(new KeyValuePair<ParametroConfiguracion, int>(d, v));
            }

            var cambiadas = new List<string>();
            foreach (var kv in nuevos)
            {
                var anterior = Entero(kv.Key.Clave);
                var guardado = LeerCrudo(kv.Key.Clave);
                if (anterior == kv.Value && guardado == kv.Value.ToString()) continue;
                GuardarValor(kv.Key.Clave, kv.Value.ToString(), anterior.ToString());
                cambiadas.Add(kv.Key.Clave);
                // Si lo guardado no era el valor en uso (faltaba o era invalido) se aclara.
                var nota = guardado == anterior.ToString() ? "" : " (guardado antes: " + (guardado ?? "sin valor") + ")";
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo,
                    $"{kv.Key.Clave}: {anterior} -> {kv.Value}{nota}", SeveridadBitacora.Warning);
            }
            return cambiadas;
        }

        private static string LeerCrudo(string clave)
        {
            try { return _dal.Obtener(clave); }
            catch (SqlException) { return null; }
        }

        // Si la tabla falta (base restaurada de antes de que existiera), se crea y se
        // reintenta una vez (mismo criterio que BO_Backup).
        private static void GuardarValor(string clave, string valor, string enUso)
        {
            try { _dal.Guardar(clave, valor, Auditoria.UsuarioActual(), enUso); }
            catch (SqlException)
            {
                try
                {
                    _dal.AsegurarTabla();
                    _dal.Guardar(clave, valor, Auditoria.UsuarioActual(), enUso);
                }
                catch (SqlException ex)
                {
                    Trace.TraceError("[Configuracion] no se pudo guardar " + clave + ": " + ex.Message);
                    throw new ExcepcionNegocio(Textos.T("ERR_CONFIG_GUARDAR"));
                }
            }
        }
    }
}
