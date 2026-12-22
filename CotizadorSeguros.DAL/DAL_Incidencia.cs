using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Incidencias y su historial (RF-06). Las dos tablas son selladas con DVH generico.
    // La descripcion va cifrada: puede traer IP, datos de un error o lo que escribio
    // el usuario.
    public class DAL_Incidencia : BaseDAL
    {
        private const string Tabla = "Incidencia";
        private const string TablaHistorial = "IncidenciaHistorial";
        public const int MaxLargoAcciones = 1000;
        public const int MaxLargoComentario = 1000;

        private static readonly string ColumnasSelect = @"
            i.Id, i.Numero, i.Tipo, i.Origen, i.Fuente, i.Severidad, i.Estado, i.Titulo, "
            + Descifrar("i.Descripcion") + @" AS Descripcion,
            i.ReportadaPor, r.NombreUsuario AS NombreReportadaPor, i.AsignadaA, a.NombreUsuario AS NombreAsignadaA,
            i.FechaDeteccion, i.FechaUltimoEvento, i.Ocurrencias, i.FechaResolucion, i.FechaCierre,
            i.AccionesTomadas, i.EventoBitacoraId";

        private const string From = @"
            FROM Incidencia i
            LEFT JOIN Usuario r ON r.Id = i.ReportadaPor
            LEFT JOIN Usuario a ON a.Id = i.AsignadaA";

        // Alta con el numero del dia (INC-yyyyMMdd-nnn) y la primera entrada del
        // historial. El numero se calcula con el lock exclusivo de la tabla tomado:
        // dos altas en paralelo no repiten numero.
        public int Alta(Incidencia inc, string comentario) => EscribirSellado(Tabla, () =>
        {
            var prefijo = "INC-" + inc.FechaDeteccion.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture) + "-";
            var delDia = Convert.ToInt32(EscribirEscalar(
                "SELECT COUNT(*) FROM Incidencia WHERE Numero LIKE @P + '%'",
                new[] { Parametro("@P", prefijo, SqlDbType.NVarChar, 20) }));
            inc.Numero = prefijo + (delDia + 1).ToString("000");

            var id = (int)EscribirEscalar(@"
                INSERT INTO Incidencia (Numero, Tipo, Origen, Fuente, Severidad, Estado, Titulo, Descripcion,
                    ReportadaPor, AsignadaA, FechaDeteccion, FechaUltimoEvento, Ocurrencias, EventoBitacoraId)
                OUTPUT INSERTED.Id
                VALUES (@Numero, @Tipo, @Origen, @Fuente, @Severidad, @Estado, @Titulo, " + Cifrar("@Descripcion") + @",
                    @ReportadaPor, @AsignadaA, @Fecha, @Fecha, 1, @Evento)",
                new[]
                {
                    Parametro("@Numero", inc.Numero, SqlDbType.NVarChar, 20),
                    Parametro("@Tipo", inc.Tipo.ToString()),
                    Parametro("@Origen", inc.Origen.ToString()),
                    Parametro("@Fuente", inc.Fuente ?? "", SqlDbType.NVarChar, 40),
                    Parametro("@Severidad", inc.Severidad.ToString()),
                    Parametro("@Estado", inc.Estado.ToString()),
                    Parametro("@Titulo", inc.Titulo, SqlDbType.NVarChar, 100),
                    Parametro("@Descripcion", inc.Descripcion ?? "", SqlDbType.NVarChar, -1),
                    Parametro("@ReportadaPor", (object)inc.ReportadaPor ?? DBNull.Value),
                    Parametro("@AsignadaA", (object)inc.AsignadaA ?? DBNull.Value),
                    Parametro("@Fecha", inc.FechaDeteccion),
                    Parametro("@Evento", (object)inc.EventoBitacoraId ?? DBNull.Value)
                });
            inc.Id = id;
            inc.FechaUltimoEvento = inc.FechaDeteccion;
            SellarAlta(Tabla, id);
            AltaHistorial(id, inc.FechaDeteccion, inc.ReportadaPor, null, inc.Estado, comentario);
            return id;
        });

        // Pendiente (Abierta o EnAnalisis) del mismo tipo y fuente con un evento desde "desde".
        public Incidencia BuscarPendienteReciente(TipoIncidencia tipo, string fuente, DateTime desde)
        {
            var t = Leer("SELECT TOP 1 " + ColumnasSelect + From + @"
                WHERE i.Tipo = @Tipo AND i.Fuente = @Fuente AND i.Estado IN ('Abierta', 'EnAnalisis')
                  AND i.FechaUltimoEvento >= @Desde
                ORDER BY i.FechaUltimoEvento DESC, i.Id DESC",
                new[] { Parametro("@Tipo", tipo.ToString()), Parametro("@Fuente", fuente ?? "", SqlDbType.NVarChar, 40), Parametro("@Desde", desde) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0]);
        }

        // Un evento mas sobre una incidencia pendiente: suma la ocurrencia y lo anota
        // en el historial (sin cambio de estado).
        public void SumarEvento(int id, DateTime fecha, string comentario) => EscribirSellado(Tabla, () =>
        {
            Escribir("UPDATE Incidencia SET Ocurrencias = Ocurrencias + 1, FechaUltimoEvento = @F WHERE Id = @Id",
                new[] { Parametro("@F", fecha), Parametro("@Id", id) });
            SellarFila(Tabla, id);
            var estado = (string)EscribirEscalar("SELECT Estado FROM Incidencia WHERE Id = @Id", new[] { Parametro("@Id", id) });
            var e = (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), estado);
            AltaHistorial(id, fecha, null, e, e, comentario);
        });

        // Cambio de estado con su comentario. Devuelve false si el estado ya no era
        // "anterior" (otro lo cambio mientras tanto).
        public bool CambiarEstado(int id, EstadoIncidencia anterior, EstadoIncidencia nuevo, DateTime fecha,
                                  DateTime? fechaResolucion, DateTime? fechaCierre, string acciones, int? usuario, string comentario)
            => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir(@"
                UPDATE Incidencia SET Estado = @Nuevo, FechaResolucion = @FR, FechaCierre = @FC,
                       AccionesTomadas = @Acciones
                WHERE Id = @Id AND Estado = @Anterior",
                new[]
                {
                    Parametro("@Nuevo", nuevo.ToString()), Parametro("@Anterior", anterior.ToString()),
                    Parametro("@FR", (object)fechaResolucion ?? DBNull.Value), Parametro("@FC", (object)fechaCierre ?? DBNull.Value),
                    Parametro("@Acciones", (object)acciones ?? DBNull.Value, SqlDbType.NVarChar, MaxLargoAcciones),
                    Parametro("@Id", id)
                });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            AltaHistorial(id, fecha, usuario, anterior, nuevo, comentario);
            return true;
        });

        public void Asignar(int id, int? responsable, DateTime fecha, int? usuario, string comentario) => EscribirSellado(Tabla, () =>
        {
            Escribir("UPDATE Incidencia SET AsignadaA = @A WHERE Id = @Id",
                new[] { Parametro("@A", (object)responsable ?? DBNull.Value), Parametro("@Id", id) });
            SellarFila(Tabla, id);
            var estado = (string)EscribirEscalar("SELECT Estado FROM Incidencia WHERE Id = @Id", new[] { Parametro("@Id", id) });
            var e = (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), estado);
            AltaHistorial(id, fecha, usuario, e, e, comentario);
        });

        // El historial es otra tabla sellada: su lock se toma dentro de la misma transaccion.
        private void AltaHistorial(int incidenciaId, DateTime fecha, int? usuario, EstadoIncidencia? anterior,
                                   EstadoIncidencia nuevo, string comentario) => EscribirSellado(TablaHistorial, () =>
        {
            var id = (int)EscribirEscalar(@"
                INSERT INTO IncidenciaHistorial (IncidenciaId, Fecha, UsuarioId, EstadoAnterior, EstadoNuevo, Comentario)
                OUTPUT INSERTED.Id
                VALUES (@Inc, @Fecha, @Usuario, @Anterior, @Nuevo, @Comentario)",
                new[]
                {
                    Parametro("@Inc", incidenciaId), Parametro("@Fecha", fecha),
                    Parametro("@Usuario", (object)usuario ?? DBNull.Value),
                    Parametro("@Anterior", anterior.HasValue ? (object)anterior.Value.ToString() : DBNull.Value),
                    Parametro("@Nuevo", nuevo.ToString()),
                    Parametro("@Comentario", Recortar(comentario, MaxLargoComentario), SqlDbType.NVarChar, MaxLargoComentario)
                });
            SellarAlta(TablaHistorial, id);
            return id;
        });

        public Incidencia ObtenerPorId(int id)
        {
            var t = Leer("SELECT " + ColumnasSelect + From + " WHERE i.Id = @Id", new[] { Parametro("@Id", id) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0]);
        }

        public List<Incidencia> Listar(FiltroIncidencia f)
        {
            var p = new List<SqlParameter> { Parametro("@Max", Math.Max(1, f.Maximo)) };
            var w = new StringBuilder(" WHERE 1 = 1");
            if (f.Estado.HasValue) { w.Append(" AND i.Estado = @Estado"); p.Add(Parametro("@Estado", f.Estado.Value.ToString())); }
            if (f.Tipo.HasValue) { w.Append(" AND i.Tipo = @Tipo"); p.Add(Parametro("@Tipo", f.Tipo.Value.ToString())); }
            if (f.Severidad.HasValue) { w.Append(" AND i.Severidad = @Sev"); p.Add(Parametro("@Sev", f.Severidad.Value.ToString())); }
            if (f.Desde.HasValue) { w.Append(" AND i.FechaDeteccion >= @Desde"); p.Add(Parametro("@Desde", f.Desde.Value)); }
            if (f.Hasta.HasValue) { w.Append(" AND i.FechaDeteccion < @Hasta"); p.Add(Parametro("@Hasta", f.Hasta.Value)); }
            if (f.ReportadaPor.HasValue) { w.Append(" AND i.ReportadaPor = @Rep AND i.Origen = 'ReportadaPorUsuario'"); p.Add(Parametro("@Rep", f.ReportadaPor.Value)); }
            var t = Leer("SELECT TOP (@Max) " + ColumnasSelect + From + w + " ORDER BY i.FechaDeteccion DESC, i.Id DESC", p);
            var lista = new List<Incidencia>();
            foreach (DataRow r in t.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public List<IncidenciaHistorial> Historial(int incidenciaId)
        {
            var t = Leer(@"
                SELECT h.Id, h.IncidenciaId, h.Fecha, h.UsuarioId, u.NombreUsuario, h.EstadoAnterior, h.EstadoNuevo, h.Comentario
                FROM IncidenciaHistorial h LEFT JOIN Usuario u ON u.Id = h.UsuarioId
                WHERE h.IncidenciaId = @Id ORDER BY h.Id",
                new[] { Parametro("@Id", incidenciaId) });
            var lista = new List<IncidenciaHistorial>();
            foreach (DataRow r in t.Rows)
                lista.Add(new IncidenciaHistorial
                {
                    Id = (int)r["Id"],
                    IncidenciaId = (int)r["IncidenciaId"],
                    Fecha = (DateTime)r["Fecha"],
                    UsuarioId = r["UsuarioId"] == DBNull.Value ? (int?)null : (int)r["UsuarioId"],
                    NombreUsuario = r["NombreUsuario"] as string,
                    EstadoAnterior = r["EstadoAnterior"] == DBNull.Value ? (EstadoIncidencia?)null
                        : (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), (string)r["EstadoAnterior"]),
                    EstadoNuevo = (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), (string)r["EstadoNuevo"]),
                    Comentario = r["Comentario"] as string
                });
            return lista;
        }

        // Pendientes ahora, y resueltas desde "desde" (y cuantas dentro del objetivo).
        public IndicadoresIncidencias Indicadores(DateTime desde, int minutosObjetivo)
        {
            var t = Leer(@"
                SELECT
                    (SELECT COUNT(*) FROM Incidencia WHERE Estado IN ('Abierta', 'EnAnalisis')) AS Abiertas,
                    (SELECT COUNT(*) FROM Incidencia WHERE FechaResolucion >= @Desde) AS Resueltas,
                    (SELECT COUNT(*) FROM Incidencia WHERE FechaResolucion >= @Desde
                        AND DATEDIFF(SECOND, FechaDeteccion, FechaResolucion) <= @Objetivo * 60) AS EnObjetivo",
                new[] { Parametro("@Desde", desde), Parametro("@Objetivo", minutosObjetivo) });
            var r = t.Rows[0];
            return new IndicadoresIncidencias
            {
                Abiertas = Convert.ToInt32(r["Abiertas"]),
                Resueltas = Convert.ToInt32(r["Resueltas"]),
                ResueltasEnObjetivo = Convert.ToInt32(r["EnObjetivo"])
            };
        }

        public int ContarReportesDesde(int usuarioId, DateTime desde) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM Incidencia WHERE ReportadaPor = @U AND Origen = 'ReportadaPorUsuario' AND FechaDeteccion >= @D",
            new[] { Parametro("@U", usuarioId), Parametro("@D", desde) }));

        private static string Recortar(string s, int max) =>
            string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s.Substring(0, max));

        private static Incidencia Mapear(DataRow r) => new Incidencia
        {
            Id = (int)r["Id"],
            Numero = (string)r["Numero"],
            Tipo = (TipoIncidencia)Enum.Parse(typeof(TipoIncidencia), (string)r["Tipo"]),
            Origen = (OrigenIncidencia)Enum.Parse(typeof(OrigenIncidencia), (string)r["Origen"]),
            Fuente = r["Fuente"] as string,
            Severidad = (SeveridadBitacora)Enum.Parse(typeof(SeveridadBitacora), (string)r["Severidad"]),
            Estado = (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), (string)r["Estado"]),
            Titulo = (string)r["Titulo"],
            Descripcion = r["Descripcion"] as string,
            ReportadaPor = r["ReportadaPor"] == DBNull.Value ? (int?)null : (int)r["ReportadaPor"],
            NombreReportadaPor = r["NombreReportadaPor"] as string,
            AsignadaA = r["AsignadaA"] == DBNull.Value ? (int?)null : (int)r["AsignadaA"],
            NombreAsignadaA = r["NombreAsignadaA"] as string,
            FechaDeteccion = (DateTime)r["FechaDeteccion"],
            FechaUltimoEvento = (DateTime)r["FechaUltimoEvento"],
            Ocurrencias = (int)r["Ocurrencias"],
            FechaResolucion = r["FechaResolucion"] == DBNull.Value ? (DateTime?)null : (DateTime)r["FechaResolucion"],
            FechaCierre = r["FechaCierre"] == DBNull.Value ? (DateTime?)null : (DateTime)r["FechaCierre"],
            AccionesTomadas = r["AccionesTomadas"] as string,
            EventoBitacoraId = r["EventoBitacoraId"] == DBNull.Value ? (int?)null : (int)r["EventoBitacoraId"]
        };
    }
}
