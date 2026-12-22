using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Sesiones de los usuarios (M-06). Tabla sellada con DVH generico.
    //  - Del token de la cookie solo se guarda su SHA-256 (hex): se busca por el hash.
    //  - La IP y el navegador van cifrados (dato personal); IpHash = dbo.fn_HashIp(IP).
    //  - Cada cambio vuelve a sellar solo las filas que toca (resellar otras taparia
    //    una adulteracion), en la misma transaccion y con el lock de la tabla.
    public class DAL_SesionActiva : BaseDAL
    {
        public const string Tabla = "SesionActiva";
        public const int MaxLargoNavegador = 300;

        private static readonly string ColumnasSelect = @"
            s.Id, s.UsuarioId, u.NombreUsuario, " + Descifrar("s.Ip") + @" AS Ip, "
            + Descifrar("s.Navegador") + @" AS Navegador, s.Inicio, s.UltimoAcceso,
            s.CerradaEn, s.CerradaPor, s.MotivoCierre";

        public int Abrir(int usuarioId, string tokenHash, string ip, string navegador, DateTime ahora) => EscribirSellado(Tabla, () =>
        {
            var id = (int)EscribirEscalar(@"
                INSERT INTO SesionActiva (UsuarioId, TokenHash, IpHash, Ip, Navegador, Inicio, UltimoAcceso)
                OUTPUT INSERTED.Id
                VALUES (@U, @H, CASE WHEN @Ip IS NULL THEN NULL ELSE dbo.fn_HashIp(@Ip) END, "
                + Cifrar("@Ip") + ", " + Cifrar("@Nav") + ", @A, @A)",
                new[]
                {
                    Parametro("@U", usuarioId),
                    Parametro("@H", tokenHash, SqlDbType.NVarChar, 64),
                    Parametro("@Ip", (object)ip ?? DBNull.Value, SqlDbType.NVarChar, 64),
                    Parametro("@Nav", (object)Recortar(navegador) ?? DBNull.Value, SqlDbType.NVarChar, MaxLargoNavegador),
                    Parametro("@A", ahora)
                });
            SellarAlta(Tabla, id);
            return id;
        });

        private static string Recortar(string navegador) =>
            navegador != null && navegador.Length > MaxLargoNavegador ? navegador.Substring(0, MaxLargoNavegador) : navegador;

        // Estado de la sesion para validar un pedido: solo si el hash del token es el de
        // esa fila (el Id solo no alcanza: viene de la sesion de ASP.NET). Sin descifrar nada.
        public SesionActiva ObtenerParaValidar(int id, string tokenHash)
        {
            var t = Leer(@"SELECT Id, UsuarioId, Inicio, UltimoAcceso, CerradaEn, CerradaPor, MotivoCierre
                           FROM SesionActiva WHERE Id = @Id AND TokenHash = @H",
                new[] { Parametro("@Id", id), Parametro("@H", tokenHash ?? "", SqlDbType.NVarChar, 64) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0], false);
        }

        public SesionActiva ObtenerPorId(int id)
        {
            var t = Leer("SELECT " + ColumnasSelect + @" FROM SesionActiva s
                          INNER JOIN Usuario u ON u.Id = s.UsuarioId WHERE s.Id = @Id",
                new[] { Parametro("@Id", id) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0], true);
        }

        // Ultimo acceso: lo actualiza la BO como mucho una vez por minuto.
        public bool RegistrarAcceso(int id, DateTime ahora) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir("UPDATE SesionActiva SET UltimoAcceso = @A WHERE Id = @Id AND CerradaEn IS NULL AND UltimoAcceso < @A",
                new[] { Parametro("@A", ahora), Parametro("@Id", id) });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            return true;
        });

        // Cierra una sesion abierta. Devuelve false si ya estaba cerrada (o no existe).
        public bool Cerrar(int id, DateTime ahora, int? cerradaPor, MotivoCierreSesion motivo) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir(@"UPDATE SesionActiva SET CerradaEn = @A, CerradaPor = @Por, MotivoCierre = @M
                                   WHERE Id = @Id AND CerradaEn IS NULL",
                new[]
                {
                    Parametro("@A", ahora), Parametro("@Por", (object)cerradaPor ?? DBNull.Value, SqlDbType.Int),
                    Parametro("@M", motivo.ToString()), Parametro("@Id", id)
                });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            return true;
        });

        // Cierra todas las sesiones abiertas de un usuario, salvo (si se indica) una.
        public int CerrarDeUsuario(int usuarioId, int? excepto, DateTime ahora, int? cerradaPor, MotivoCierreSesion motivo) =>
            CerrarDonde("UsuarioId = @U AND (@Excepto IS NULL OR Id <> @Excepto)", ahora, cerradaPor, motivo,
                Parametro("@U", usuarioId), Parametro("@Excepto", (object)excepto ?? DBNull.Value, SqlDbType.Int));

        // Cierra las sesiones sin actividad desde antes del limite.
        public int CerrarInactivas(DateTime limite, DateTime ahora) =>
            CerrarDonde("UltimoAcceso < @Limite", ahora, null, MotivoCierreSesion.Vencimiento, Parametro("@Limite", limite));

        private int CerrarDonde(string filtro, DateTime ahora, int? cerradaPor, MotivoCierreSesion motivo, params SqlParameter[] ps) =>
            EscribirSellado(Tabla, () =>
            {
                var t = Leer("SELECT Id FROM SesionActiva WHERE CerradaEn IS NULL AND " + filtro, ps);
                if (t.Rows.Count == 0) return 0;
                var ids = new List<int>(t.Rows.Count);
                foreach (DataRow r in t.Rows) ids.Add((int)r["Id"]);
                // Son enteros: se pueden concatenar sin riesgo de inyeccion.
                var lista = string.Join(",", ids);
                Escribir("UPDATE SesionActiva SET CerradaEn = @A, CerradaPor = @Por, MotivoCierre = @M WHERE Id IN (" + lista + ")",
                    new[]
                    {
                        Parametro("@A", ahora), Parametro("@Por", (object)cerradaPor ?? DBNull.Value, SqlDbType.Int),
                        Parametro("@M", motivo.ToString())
                    });
                Sellar(Tabla, "Id IN (" + lista + ")");
                return ids.Count;
            });

        // Sesiones abiertas: todas (webmaster) o las de un usuario (Mis sesiones).
        public List<SesionActiva> ListarAbiertas(int? usuarioId)
        {
            var t = Leer("SELECT " + ColumnasSelect + @" FROM SesionActiva s
                          INNER JOIN Usuario u ON u.Id = s.UsuarioId
                          WHERE s.CerradaEn IS NULL AND (@U IS NULL OR s.UsuarioId = @U)
                          ORDER BY s.UltimoAcceso DESC, s.Id DESC",
                new[] { Parametro("@U", (object)usuarioId ?? DBNull.Value, SqlDbType.Int) });
            var lista = new List<SesionActiva>(t.Rows.Count);
            foreach (DataRow r in t.Rows) lista.Add(Mapear(r, true));
            return lista;
        }

        public int ContarAbiertas(int usuarioId) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM SesionActiva WHERE UsuarioId = @U AND CerradaEn IS NULL",
            new[] { Parametro("@U", usuarioId) }));

        private static SesionActiva Mapear(DataRow r, bool completa)
        {
            var s = new SesionActiva
            {
                Id = (int)r["Id"],
                UsuarioId = (int)r["UsuarioId"],
                Inicio = (DateTime)r["Inicio"],
                UltimoAcceso = (DateTime)r["UltimoAcceso"],
                CerradaEn = r["CerradaEn"] == DBNull.Value ? (DateTime?)null : (DateTime)r["CerradaEn"],
                CerradaPor = r["CerradaPor"] == DBNull.Value ? (int?)null : (int)r["CerradaPor"]
            };
            if (r["MotivoCierre"] != DBNull.Value && Enum.TryParse((string)r["MotivoCierre"], out MotivoCierreSesion m)) s.MotivoCierre = m;
            if (completa)
            {
                s.NombreUsuario = r["NombreUsuario"] as string;
                s.Ip = r["Ip"] as string;
                s.Navegador = r["Navegador"] as string;
            }
            return s;
        }
    }
}
