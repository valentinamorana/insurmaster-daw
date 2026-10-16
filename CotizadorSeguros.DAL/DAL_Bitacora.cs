using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class FiltroBitacora
    {
        public int? UsuarioId { get; set; }
        public string Modulo { get; set; }
        public TipoEventoBitacora? TipoEvento { get; set; }
        public SeveridadBitacora? Severidad { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanioPagina { get; set; } = 50;
        // Columna por la que se ordena (ver DAL_Bitacora.Ordenables); por defecto
        // la fecha, del mas nuevo al mas viejo.
        public string OrdenarPor { get; set; } = "Fecha";
        public bool Ascendente { get; set; }
    }

    public class ResultadoBitacora
    {
        public List<EventoBitacora> Eventos { get; set; } = new List<EventoBitacora>();
        public int TotalRegistros { get; set; }
    }

    public class DAL_Bitacora : BaseDAL
    {
        private const string Tabla = "EventoBitacora";

        // Descripcion e IP van cifradas: el detalle de un evento puede incluir datos
        // del negocio (DNI importados, motivos, errores) y la IP es dato personal.
        private static readonly string ColumnasSelect = @"
            Id, Fecha, UsuarioId, NombreUsuario, TipoEvento, Modulo, "
            + ColumnaDescifrada("Descripcion") + ", Severidad, " + ColumnaDescifrada("IpAddress");

        public int Alta(EventoBitacora ev) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO EventoBitacora (Fecha, UsuarioId, NombreUsuario, TipoEvento, Modulo, Descripcion, Severidad, IpAddress)
                OUTPUT INSERTED.Id
                VALUES (@Fecha, @UsuarioId, @NombreUsuario, @TipoEvento, @Modulo, "
                + Cifrar("@Descripcion") + ", @Severidad, " + Cifrar("@IpAddress") + ")";

            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@Fecha", ev.Fecha),
                Parametro("@UsuarioId", (object)ev.UsuarioId ?? DBNull.Value),
                Parametro("@NombreUsuario", (object)ev.NombreUsuario ?? DBNull.Value),
                Parametro("@TipoEvento", ev.TipoEvento.ToString()),
                Parametro("@Modulo", ev.Modulo ?? string.Empty),
                Parametro("@Descripcion", ev.Descripcion ?? string.Empty),
                Parametro("@Severidad", ev.Severidad.ToString()),
                Parametro("@IpAddress", (object)ev.IpAddress ?? DBNull.Value)
            });
            ev.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        // Columnas por las que se puede ordenar y su expresion SQL. Es una lista
        // cerrada: el nombre que llega de la grilla nunca se concatena al SQL.
        // La severidad se ordena por gravedad (no alfabeticamente). Descripcion e IP
        // van cifradas y no se ofrecen.
        private static readonly Dictionary<string, string> Ordenables =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Id"] = "Id",
                ["Fecha"] = "Fecha",
                ["Severidad"] = "CASE Severidad WHEN 'Info' THEN 1 WHEN 'Warning' THEN 2 WHEN 'Error' THEN 3 WHEN 'Critical' THEN 4 ELSE 0 END",
                ["TipoEvento"] = "TipoEvento",
                ["Modulo"] = "Modulo",
                ["NombreUsuario"] = "NombreUsuario"
            };

        public static bool EsOrdenable(string columna) =>
            !string.IsNullOrEmpty(columna) && Ordenables.ContainsKey(columna);

        private static string OrderBy(FiltroBitacora filtro)
        {
            var sentido = filtro.Ascendente ? " ASC" : " DESC";
            var expresion = EsOrdenable(filtro.OrdenarPor) ? Ordenables[filtro.OrdenarPor] : "Fecha";
            // Id desempata (y deja el orden estable entre paginas).
            return " ORDER BY " + expresion + sentido + ", Id" + sentido + " ";
        }

        public ResultadoBitacora Listar(FiltroBitacora filtro)
        {
            if (filtro == null) filtro = new FiltroBitacora();
            if (filtro.Pagina < 1) filtro.Pagina = 1;
            if (filtro.TamanioPagina < 1) filtro.TamanioPagina = 50;
            if (filtro.TamanioPagina > 500) filtro.TamanioPagina = 500;

            var where = new StringBuilder(" WHERE 1=1 ");
            var parametros = new List<SqlParameter>();

            if (filtro.UsuarioId.HasValue)
            {
                where.Append(" AND UsuarioId = @UsuarioId ");
                parametros.Add(Parametro("@UsuarioId", filtro.UsuarioId.Value));
            }
            if (!string.IsNullOrWhiteSpace(filtro.Modulo))
            {
                where.Append(" AND Modulo = @Modulo ");
                parametros.Add(Parametro("@Modulo", filtro.Modulo));
            }
            if (filtro.TipoEvento.HasValue)
            {
                where.Append(" AND TipoEvento = @TipoEvento ");
                parametros.Add(Parametro("@TipoEvento", filtro.TipoEvento.Value.ToString()));
            }
            if (filtro.Severidad.HasValue)
            {
                where.Append(" AND Severidad = @Severidad ");
                parametros.Add(Parametro("@Severidad", filtro.Severidad.Value.ToString()));
            }
            if (filtro.Desde.HasValue)
            {
                where.Append(" AND Fecha >= @Desde ");
                parametros.Add(Parametro("@Desde", filtro.Desde.Value));
            }
            if (filtro.Hasta.HasValue)
            {
                where.Append(" AND Fecha < @Hasta ");
                parametros.Add(Parametro("@Hasta", filtro.Hasta.Value));
            }

            // 1. Total
            var sqlCount = "SELECT COUNT(*) FROM EventoBitacora" + where;
            var total = (int)EscribirEscalar(sqlCount, parametros);

            // 2. Pagina (OFFSET / FETCH NEXT requiere ORDER BY)
            // Un SqlParameter solo puede pertenecer a un SqlCommand a la vez: los de
            // arriba ya quedaron en el comando del count, asi que clonamos para la pagina.
            var parametrosPagina = parametros.Select(p => (SqlParameter)((ICloneable)p).Clone()).ToList();
            var offset = (filtro.Pagina - 1) * filtro.TamanioPagina;
            var sqlPage = "SELECT " + ColumnasSelect + " FROM EventoBitacora" + where +
                          OrderBy(filtro) +
                          " OFFSET @Offset ROWS FETCH NEXT @Tamanio ROWS ONLY";
            parametrosPagina.Add(Parametro("@Offset", offset));
            parametrosPagina.Add(Parametro("@Tamanio", filtro.TamanioPagina));

            var tabla = Leer(sqlPage, parametrosPagina);
            var res = new ResultadoBitacora { TotalRegistros = total };
            foreach (DataRow row in tabla.Rows) res.Eventos.Add(Mapear(row));
            return res;
        }

        // Eventos desde una fecha, sin paginar (exportacion a PDF). Trae como
        // mucho "maximo" filas, las mas recientes primero.
        public List<EventoBitacora> ListarDesde(DateTime desde, int maximo)
        {
            var sql = "SELECT TOP (@Maximo) " + ColumnasSelect + " FROM EventoBitacora" +
                      " WHERE Fecha >= @Desde ORDER BY Fecha DESC, Id DESC";
            var tabla = Leer(sql, new[] { Parametro("@Maximo", maximo), Parametro("@Desde", desde) });
            var lista = new List<EventoBitacora>();
            foreach (DataRow row in tabla.Rows) lista.Add(Mapear(row));
            return lista;
        }

        public List<string> ListarModulosDistintos()
        {
            var tabla = Leer("SELECT DISTINCT Modulo FROM EventoBitacora ORDER BY Modulo");
            var lista = new List<string>();
            foreach (DataRow row in tabla.Rows) lista.Add(row["Modulo"]?.ToString());
            return lista;
        }

        private static EventoBitacora Mapear(DataRow row)
        {
            TipoEventoBitacora tipo;
            Enum.TryParse(row["TipoEvento"]?.ToString(), out tipo);
            SeveridadBitacora sev;
            Enum.TryParse(row["Severidad"]?.ToString(), out sev);
            return new EventoBitacora
            {
                Id = (int)row["Id"],
                Fecha = (DateTime)row["Fecha"],
                UsuarioId = row["UsuarioId"] == DBNull.Value ? (int?)null : (int)row["UsuarioId"],
                NombreUsuario = row["NombreUsuario"] == DBNull.Value ? null : (string)row["NombreUsuario"],
                TipoEvento = tipo,
                Modulo = (string)row["Modulo"],
                Descripcion = row["Descripcion"] as string ?? string.Empty,
                Severidad = sev,
                IpAddress = row["IpAddress"] == DBNull.Value ? null : (string)row["IpAddress"]
            };
        }
    }
}
