using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Registro de intentos de inicio de sesion (RF-02). Tabla sellada con DVH
    // generico. El nombre ingresado y la IP van cifrados (dato personal); para
    // agrupar por IP se guarda ademas IpHash = dbo.fn_HashIp(IP), un hash con la
    // clave del certificado: sin ella no se puede averiguar la IP probando las 2^32.
    public class DAL_IntentoLogin : BaseDAL
    {
        private const string Tabla = "IntentoLogin";
        public const int MaxLargoNombre = 100;

        private static readonly string ColumnasSelect = @"
            i.Id, i.Fecha, " + Descifrar("i.NombreIngresado") + @" AS NombreIngresado, i.UsuarioId,
            u.NombreUsuario, i.Exitoso, i.Motivo, i.NumeroIntento, " + Descifrar("i.Ip") + " AS Ip";

        public int Alta(IntentoLogin intento) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO IntentoLogin (Fecha, NombreIngresado, UsuarioId, Exitoso, Motivo, NumeroIntento, Ip, IpHash)
                OUTPUT INSERTED.Id
                VALUES (@Fecha, " + Cifrar("@Nombre") + @", @UsuarioId, @Exitoso, @Motivo, @Numero, "
                + Cifrar("@Ip") + ", CASE WHEN @Ip IS NULL THEN NULL ELSE dbo.fn_HashIp(@Ip) END)";

            var nombre = intento.NombreIngresado;
            if (nombre != null && nombre.Length > MaxLargoNombre) nombre = nombre.Substring(0, MaxLargoNombre);
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@Fecha", intento.Fecha),
                Parametro("@Nombre", (object)nombre ?? DBNull.Value, SqlDbType.NVarChar, MaxLargoNombre),
                Parametro("@UsuarioId", (object)intento.UsuarioId ?? DBNull.Value),
                Parametro("@Exitoso", intento.Exitoso),
                Parametro("@Motivo", intento.Motivo.ToString()),
                Parametro("@Numero", (object)intento.NumeroIntento ?? DBNull.Value),
                Parametro("@Ip", (object)intento.Ip ?? DBNull.Value, SqlDbType.NVarChar, 64)
            });
            intento.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        private static string Where(FiltroIntentoLogin f, List<SqlParameter> parametros)
        {
            var where = new StringBuilder(" WHERE 1=1 ");
            if (f.UsuarioId.HasValue)
            {
                where.Append(" AND i.UsuarioId = @UsuarioId ");
                parametros.Add(Parametro("@UsuarioId", f.UsuarioId.Value));
            }
            if (f.Exitoso.HasValue)
            {
                where.Append(" AND i.Exitoso = @Exitoso ");
                parametros.Add(Parametro("@Exitoso", f.Exitoso.Value));
            }
            if (f.Motivo.HasValue)
            {
                where.Append(" AND i.Motivo = @Motivo ");
                parametros.Add(Parametro("@Motivo", f.Motivo.Value.ToString()));
            }
            if (f.Desde.HasValue)
            {
                where.Append(" AND i.Fecha >= @Desde ");
                parametros.Add(Parametro("@Desde", f.Desde.Value));
            }
            if (f.Hasta.HasValue)
            {
                where.Append(" AND i.Fecha < @Hasta ");
                parametros.Add(Parametro("@Hasta", f.Hasta.Value));
            }
            return where.ToString();
        }

        private const string Desde = " FROM IntentoLogin i LEFT JOIN Usuario u ON u.Id = i.UsuarioId ";

        public ResultadoIntentosLogin Listar(FiltroIntentoLogin filtro)
        {
            if (filtro == null) filtro = new FiltroIntentoLogin();
            if (filtro.Pagina < 1) filtro.Pagina = 1;
            if (filtro.TamanioPagina < 1) filtro.TamanioPagina = 50;
            if (filtro.TamanioPagina > 5000) filtro.TamanioPagina = 5000;

            var parametros = new List<SqlParameter>();
            var where = Where(filtro, parametros);
            var total = (int)EscribirEscalar("SELECT COUNT(*)" + Desde + where, parametros);

            var parametrosPagina = parametros.Select(p => (SqlParameter)((ICloneable)p).Clone()).ToList();
            parametrosPagina.Add(Parametro("@Offset", (filtro.Pagina - 1) * filtro.TamanioPagina));
            parametrosPagina.Add(Parametro("@Tamanio", filtro.TamanioPagina));
            var tabla = Leer("SELECT " + ColumnasSelect + Desde + where +
                             " ORDER BY i.Fecha DESC, i.Id DESC OFFSET @Offset ROWS FETCH NEXT @Tamanio ROWS ONLY",
                             parametrosPagina);

            var res = new ResultadoIntentosLogin { Total = total };
            foreach (DataRow r in tabla.Rows) res.Intentos.Add(Mapear(r));
            return res;
        }

        // Totales por usuario con los mismos filtros (sin paginar). Un nombre que no es
        // de ningun usuario se agrupa por lo que se escribio.
        public List<TotalIntentosUsuario> TotalesPorUsuario(FiltroIntentoLogin filtro)
        {
            var parametros = new List<SqlParameter>();
            var where = Where(filtro ?? new FiltroIntentoLogin(), parametros);
            var sql = @"
                SELECT t.UsuarioId, t.Usuario, COUNT(*) AS Total,
                       SUM(CASE WHEN t.Exitoso = 1 THEN 1 ELSE 0 END) AS Exitosos,
                       MAX(t.Fecha) AS Ultimo
                FROM (SELECT i.UsuarioId, i.Exitoso, i.Fecha,
                             COALESCE(u.NombreUsuario, LEFT(" + Descifrar("i.NombreIngresado") + @", " + MaxLargoNombre + @")) AS Usuario
                      " + Desde + where + @") t
                GROUP BY t.UsuarioId, t.Usuario
                ORDER BY COUNT(*) DESC, t.Usuario";
            var tabla = Leer(sql, parametros);
            var lista = new List<TotalIntentosUsuario>();
            foreach (DataRow r in tabla.Rows)
            {
                var total = Convert.ToInt32(r["Total"]);
                var exitosos = Convert.ToInt32(r["Exitosos"]);
                lista.Add(new TotalIntentosUsuario
                {
                    UsuarioId = r["UsuarioId"] == DBNull.Value ? (int?)null : (int)r["UsuarioId"],
                    Usuario = r["Usuario"] as string ?? "",
                    Total = total,
                    Exitosos = exitosos,
                    Fallidos = total - exitosos,
                    UltimoIntento = (DateTime)r["Ultimo"]
                });
            }
            return lista;
        }

        // ---- Para las reglas de actividad sospechosa (RF-03) ----

        // Fallos desde una IP en la ventana, y cuantos nombres distintos se probaron
        // (descifrados en el motor: el cifrado no es determinista).
        public void ContarFallosPorIp(string ip, DateTime desde, out int fallos, out int usuariosDistintos)
        {
            var tabla = Leer(@"
                SELECT COUNT(*) AS Fallos,
                       COUNT(DISTINCT LOWER(" + Descifrar("NombreIngresado") + @")) AS Usuarios
                FROM IntentoLogin
                WHERE IpHash = dbo.fn_HashIp(@Ip) AND Fecha >= @Desde AND Exitoso = 0
                  AND Motivo <> 'IpBloqueada'",   // los rechazados por el bloqueo no lo renuevan
                new[] { Parametro("@Ip", ip, SqlDbType.NVarChar, 64), Parametro("@Desde", desde) });
            fallos = Convert.ToInt32(tabla.Rows[0]["Fallos"]);
            usuariosDistintos = Convert.ToInt32(tabla.Rows[0]["Usuarios"]);
        }

        // Fallos seguidos del usuario antes del intento con Id "hastaId" (sin contarlo):
        // los que hay desde su ultimo login exitoso anterior.
        public int FallosConsecutivosAntesDe(int usuarioId, int hastaId)
        {
            return Convert.ToInt32(EscribirEscalar(@"
                SELECT COUNT(*) FROM IntentoLogin
                WHERE UsuarioId = @U AND Id < @Hasta AND Exitoso = 0
                  AND Id > ISNULL((SELECT MAX(Id) FROM IntentoLogin WHERE UsuarioId = @U AND Id < @Hasta AND Exitoso = 1), 0)",
                new[] { Parametro("@U", usuarioId), Parametro("@Hasta", hastaId) }));
        }

        private static IntentoLogin Mapear(DataRow r)
        {
            MotivoIntentoLogin motivo;
            Enum.TryParse(r["Motivo"] as string, out motivo);
            return new IntentoLogin
            {
                Id = (int)r["Id"],
                Fecha = (DateTime)r["Fecha"],
                NombreIngresado = r["NombreIngresado"] as string,
                UsuarioId = r["UsuarioId"] == DBNull.Value ? (int?)null : (int)r["UsuarioId"],
                NombreUsuario = r["NombreUsuario"] as string,
                Exitoso = Convert.ToBoolean(r["Exitoso"]),
                Motivo = motivo,
                NumeroIntento = r["NumeroIntento"] == DBNull.Value ? (int?)null : (int)r["NumeroIntento"],
                Ip = r["Ip"] as string
            };
        }
    }
}
