using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Registro y gestion de incidencias (RF-06).
    //  - Automaticas: integridad comprometida, IP bloqueada, posible inyeccion,
    //    restore y error no controlado. Nunca cortan la operacion que las dispara.
    //  - Sin duplicados: si hay una pendiente (Abierta o EnAnalisis) del mismo tipo y
    //    fuente con un evento en la ultima hora, el evento se suma a esa.
    //  - Reportadas por el usuario: cualquier usuario con sesion; cada uno ve solo
    //    las suyas.
    //  - Gestion (lista, estado, responsable): patente GESTIONAR_INCIDENCIAS.
    public class BO_Incidencia
    {
        public const string PatenteGestionar = CodigoPatente.GestionarIncidencias;
        public const string Modulo = "Incidencias";
        public static readonly TimeSpan VentanaDuplicado = TimeSpan.FromHours(1);
        // Objetivo de recuperacion (RTO) de la documentacion: 4 horas.
        public const int ObjetivoResolucionMinutos = 240;
        public const int DiasIndicador = 30;
        public const int MaxLargoTexto = 1000;
        public const int MaxReportesPorHora = 10;

        // Fuentes de las incidencias automaticas.
        public const string FuenteIntegridad = "Integridad";
        public const string FuenteBloqueoIp = "BloqueoIp";
        public const string FuenteInyeccion = "Inyeccion";
        public const string FuenteRestore = "Restore";
        public const string FuenteError = "ErrorNoControlado";
        public const string FuenteUsuario = "Usuario";

        private static readonly DAL_Incidencia _dal = new DAL_Incidencia();

        // Reloj de las incidencias (las pruebas lo adelantan).
        internal static Func<DateTime> Ahora = () => DateTime.Now;

        // ---- Automaticas ----

        // Devuelve el Id de la incidencia (nueva o la que ya estaba), o null si no se pudo registrar.
        public static int? RegistrarAutomatica(TipoIncidencia tipo, string fuente, SeveridadBitacora severidad,
                                               string tituloClave, string descripcion, int? eventoBitacoraId = null)
        {
            try
            {
                var ahora = Ahora();
                var existente = _dal.BuscarPendienteReciente(tipo, fuente, ahora - VentanaDuplicado);
                if (existente != null)
                {
                    _dal.SumarEvento(existente.Id, ahora,
                        "Nuevo evento" + (eventoBitacoraId.HasValue ? " (bitácora #" + eventoBitacoraId + ")" : "") + ": " + Recortar(descripcion, 500));
                    return existente.Id;
                }

                var inc = new Incidencia
                {
                    Tipo = tipo,
                    Origen = OrigenIncidencia.Automatica,
                    Fuente = fuente,
                    Severidad = severidad,
                    Estado = EstadoIncidencia.Abierta,
                    Titulo = tituloClave,
                    Descripcion = descripcion,
                    FechaDeteccion = ahora,
                    EventoBitacoraId = eventoBitacoraId
                };
                var id = _dal.Alta(inc, "Incidencia abierta automáticamente");
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo,
                    $"Incidencia {inc.Numero} abierta automáticamente ({tipo}, {fuente})", severidad);
                inc.Id = id;
                AlertaIncidencia.Avisar(inc);
                return id;
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_Incidencia.RegistrarAutomatica fallo: " + ex);
                return null;
            }
        }

        // Integridad: la verificacion corre seguido (cada login, cada minuto con sesiones
        // abiertas). Se registra cuando aparece una diferencia nueva, no en cada pasada
        // que sigue viendo las mismas.
        private static string _firmaIntegridad;
        private static readonly object _lockFirma = new object();

        internal static void TrasVerificarIntegridad(IReadOnlyList<DiferenciaIntegridad> diferencias)
        {
            string firma = null;
            if (diferencias != null && diferencias.Count > 0)
                firma = string.Join(";", diferencias.Select(d => d.Tabla + "#" + d.Fila + "#" + d.Clase).OrderBy(x => x, StringComparer.Ordinal));
            lock (_lockFirma)
            {
                if (firma == null || firma == _firmaIntegridad) { _firmaIntegridad = firma; return; }
                _firmaIntegridad = firma;
            }
            var detalle = string.Join("; ", diferencias.Take(20).Select(d => d.ToString()))
                          + (diferencias.Count > 20 ? $" (y {diferencias.Count - 20} más)" : "");
            RegistrarAutomatica(TipoIncidencia.Integridad, FuenteIntegridad, SeveridadBitacora.Critical,
                "INCIDENCIA_TIT_INTEGRIDAD", $"Verificación de integridad con {diferencias.Count} diferencia(s): {detalle}");
        }

        // ---- Reportar un problema (cualquier usuario con sesion) ----

        public string Reportar(string quePaso, string queEsperaba, string pagina, string ultimoError)
        {
            var usuario = Auditoria.UsuarioActual() ?? throw new ExcepcionNegocio(Textos.T("ERR_SIN_PERMISO"));
            quePaso = (quePaso ?? "").Trim();
            queEsperaba = (queEsperaba ?? "").Trim();
            if (quePaso.Length == 0 || queEsperaba.Length == 0) throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_REPORTE_REQUERIDO"));
            if (quePaso.Length > MaxLargoTexto || queEsperaba.Length > MaxLargoTexto)
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TEXTO_LARGO", MaxLargoTexto));
            if (ValidacionTexto.TieneCaracteresInvalidos(quePaso, true) || ValidacionTexto.TieneCaracteresInvalidos(queEsperaba, true))
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TEXTO_INVALIDO"));

            var ahora = Ahora();
            if (_dal.ContarReportesDesde(usuario, ahora.AddHours(-1)) >= MaxReportesPorHora)
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_LIMITE"));

            // Solo lo que hace falta para reproducirlo: pagina, fecha, usuario y el
            // ultimo error de la sesion. Nada de datos de la pantalla.
            var descripcion = "Que paso: " + quePaso
                + "\nQue esperaba: " + queEsperaba
                + "\nPagina: " + Recortar(pagina, 200)
                + "\nFecha: " + ahora.ToString("yyyy-MM-dd HH:mm:ss")
                + "\nUsuario: " + (ContextoUsuario.NombreUsuario ?? "#" + usuario)
                + "\nÚltimo error de la sesión: " + (string.IsNullOrWhiteSpace(ultimoError) ? "-" : Recortar(ultimoError, 500));

            var inc = new Incidencia
            {
                Tipo = TipoIncidencia.Funcional,
                Origen = OrigenIncidencia.ReportadaPorUsuario,
                Fuente = FuenteUsuario,
                Severidad = SeveridadBitacora.Warning,
                Estado = EstadoIncidencia.Abierta,
                Titulo = "INCIDENCIA_TIT_REPORTE",
                Descripcion = descripcion,
                ReportadaPor = usuario,
                FechaDeteccion = ahora
            };
            _dal.Alta(inc, "Reportada por el usuario");
            BO_Bitacora.Log(TipoEventoBitacora.Alta, Modulo, $"Incidencia {inc.Numero} reportada por el usuario #{usuario}", SeveridadBitacora.Warning);
            return inc.Numero;
        }

        // Las que reporto el usuario actual (y ninguna otra).
        public List<Incidencia> MisReportes()
        {
            var usuario = Auditoria.UsuarioActual() ?? throw new ExcepcionNegocio(Textos.T("ERR_SIN_PERMISO"));
            return _dal.Listar(new FiltroIncidencia { ReportadaPor = usuario, Maximo = 200 });
        }

        // ---- Gestion (GESTIONAR_INCIDENCIAS) ----

        public List<Incidencia> Listar(FiltroIncidencia filtro)
        {
            BO_Usuario.ExigirPatente(PatenteGestionar);
            return _dal.Listar(filtro ?? new FiltroIncidencia());
        }

        // Detalle con historial: el gestor ve cualquiera; el usuario, solo las suyas.
        // A los demas se les responde como si no existiera.
        public Incidencia ObtenerDetalle(int id, out List<IncidenciaHistorial> historial)
        {
            historial = null;
            var inc = _dal.ObtenerPorId(id);
            var gestor = BO_Usuario.ActorTienePatente(PatenteGestionar);
            var propia = inc != null && inc.Origen == OrigenIncidencia.ReportadaPorUsuario
                         && inc.ReportadaPor.HasValue && inc.ReportadaPor == Auditoria.UsuarioActual();
            if (inc == null || (!gestor && !propia)) throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_NO_EXISTE"));
            historial = _dal.Historial(id);
            if (!gestor)
            {
                // El que reporto ve el estado y los comentarios, no la descripcion tecnica ni el responsable.
                inc.AsignadaA = null;
                inc.NombreAsignadaA = null;
            }
            return inc;
        }

        public static bool TransicionValida(EstadoIncidencia de, EstadoIncidencia a)
        {
            switch (de)
            {
                case EstadoIncidencia.Abierta: return a == EstadoIncidencia.EnAnalisis || a == EstadoIncidencia.Resuelta || a == EstadoIncidencia.Cerrada;
                case EstadoIncidencia.EnAnalisis: return a == EstadoIncidencia.Abierta || a == EstadoIncidencia.Resuelta || a == EstadoIncidencia.Cerrada;
                case EstadoIncidencia.Resuelta: return a == EstadoIncidencia.EnAnalisis || a == EstadoIncidencia.Cerrada;
                default: return false;   // Cerrada es final
            }
        }

        public void CambiarEstado(int id, EstadoIncidencia nuevo, string comentario, string accionesTomadas = null)
        {
            BO_Usuario.ExigirPatente(PatenteGestionar);
            comentario = ValidarComentario(comentario);
            accionesTomadas = string.IsNullOrWhiteSpace(accionesTomadas) ? null : accionesTomadas.Trim();
            if (accionesTomadas != null && (accionesTomadas.Length > DAL_Incidencia.MaxLargoAcciones || ValidacionTexto.TieneCaracteresInvalidos(accionesTomadas, true)))
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TEXTO_LARGO", DAL_Incidencia.MaxLargoAcciones));

            var inc = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_NO_EXISTE"));
            if (!TransicionValida(inc.Estado, nuevo))
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TRANSICION",
                    Textos.T("ESTADOINCIDENCIA_" + inc.Estado.ToString().ToUpperInvariant()),
                    Textos.T("ESTADOINCIDENCIA_" + nuevo.ToString().ToUpperInvariant())));

            var ahora = Ahora();
            var resolucion = inc.FechaResolucion;
            var cierre = inc.FechaCierre;
            if (nuevo == EstadoIncidencia.Resuelta) resolucion = ahora;
            else if (nuevo == EstadoIncidencia.Cerrada) { cierre = ahora; if (!resolucion.HasValue) resolucion = ahora; }
            else resolucion = null;   // vuelve a analizarse

            if (!_dal.CambiarEstado(id, inc.Estado, nuevo, ahora, resolucion, cierre, accionesTomadas ?? inc.AccionesTomadas,
                                    Auditoria.UsuarioActual(), comentario))
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_CAMBIADA"));
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, Modulo,
                $"Incidencia {inc.Numero}: {inc.Estado} -> {nuevo}", SeveridadBitacora.Info);
        }

        public void Asignar(int id, int? responsable, string comentario)
        {
            BO_Usuario.ExigirPatente(PatenteGestionar);
            comentario = string.IsNullOrWhiteSpace(comentario) ? null : ValidarComentario(comentario);
            var inc = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_NO_EXISTE"));
            if (responsable.HasValue && !ListarResponsables().Any(u => u.Id == responsable.Value))
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_RESPONSABLE"));
            var nombre = responsable.HasValue ? new DAL_Usuario().ObtenerPorId(responsable.Value)?.NombreUsuario : "-";
            _dal.Asignar(id, responsable, Ahora(), Auditoria.UsuarioActual(), comentario ?? "Responsable: " + nombre);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, Modulo, $"Incidencia {inc.Numero} asignada a {nombre}");
        }

        // Usuarios activos que pueden gestionar incidencias.
        public List<Usuario> ListarResponsables()
        {
            BO_Usuario.ExigirPatente(PatenteGestionar);
            return new DAL_Usuario().Listar(cargarComponentes: true).Where(u => u.Activo && !u.Bloqueado && u.TienePatente(PatenteGestionar)).OrderBy(u => u.NombreUsuario).ToList();
        }

        public IndicadoresIncidencias Indicadores()
        {
            BO_Usuario.ExigirPatente(PatenteGestionar);
            return _dal.Indicadores(Ahora().AddDays(-DiasIndicador), ObjetivoResolucionMinutos);
        }

        private static string ValidarComentario(string comentario)
        {
            comentario = (comentario ?? "").Trim();
            if (comentario.Length == 0) throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_COMENTARIO"));
            if (comentario.Length > DAL_Incidencia.MaxLargoComentario)
                throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TEXTO_LARGO", DAL_Incidencia.MaxLargoComentario));
            if (ValidacionTexto.TieneCaracteresInvalidos(comentario, true)) throw new ExcepcionNegocio(Textos.T("ERR_INCIDENCIA_TEXTO_INVALIDO"));
            return comentario;
        }

        private static string Recortar(string s, int max) =>
            string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s.Substring(0, max) + "...");
    }
}
