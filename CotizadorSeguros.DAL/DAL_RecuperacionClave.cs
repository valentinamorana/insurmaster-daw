using System;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Pedidos de recuperacion de contrasena (RF-07). Tabla sellada con DVH generico.
    // El token se guarda como SHA-256 (hex): se busca por el hash del que trae el link.
    public class DAL_RecuperacionClave : BaseDAL
    {
        private const string Tabla = "RecuperacionClave";

        public int Alta(int usuarioId, string tokenHash, DateTime creacion, DateTime expiracion) => EscribirSellado(Tabla, () =>
        {
            var id = (int)EscribirEscalar(@"
                INSERT INTO RecuperacionClave (UsuarioId, TokenHash, FechaCreacion, FechaExpiracion, Usado)
                OUTPUT INSERTED.Id
                VALUES (@U, @H, @C, @E, 0)",
                new[]
                {
                    Parametro("@U", usuarioId), Parametro("@H", tokenHash, SqlDbType.NVarChar, 64),
                    Parametro("@C", creacion), Parametro("@E", expiracion)
                });
            SellarAlta(Tabla, id);
            return id;
        });

        public RecuperacionClave ObtenerPorHash(string tokenHash)
        {
            var t = Leer(@"SELECT Id, UsuarioId, FechaCreacion, FechaExpiracion, Usado, FechaUso
                           FROM RecuperacionClave WHERE TokenHash = @H",
                new[] { Parametro("@H", tokenHash ?? "", SqlDbType.NVarChar, 64) });
            if (t.Rows.Count == 0) return null;
            var r = t.Rows[0];
            return new RecuperacionClave
            {
                Id = (int)r["Id"],
                UsuarioId = (int)r["UsuarioId"],
                FechaCreacion = (DateTime)r["FechaCreacion"],
                FechaExpiracion = (DateTime)r["FechaExpiracion"],
                Usado = (bool)r["Usado"],
                FechaUso = r["FechaUso"] == DBNull.Value ? (DateTime?)null : (DateTime)r["FechaUso"]
            };
        }

        // Lo marca usado solo si seguia vigente: dos envios del mismo link no pasan los dos.
        public bool MarcarUsado(int id, DateTime ahora) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir(@"UPDATE RecuperacionClave SET Usado = 1, FechaUso = @A
                                   WHERE Id = @Id AND Usado = 0 AND FechaExpiracion > @A",
                new[] { Parametro("@A", ahora), Parametro("@Id", id) });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            return true;
        });

        // Al restablecer, los demas links pendientes del usuario dejan de servir.
        public void InvalidarPendientes(int usuarioId, DateTime ahora) => EscribirSellado(Tabla, () =>
        {
            // Se resellan solo las filas que se cambian (resellar otras taparia una adulteracion).
            var t = Leer("SELECT Id FROM RecuperacionClave WHERE UsuarioId = @U AND Usado = 0", new[] { Parametro("@U", usuarioId) });
            foreach (DataRow r in t.Rows)
            {
                var id = (int)r["Id"];
                Escribir("UPDATE RecuperacionClave SET Usado = 1, FechaUso = @A WHERE Id = @Id",
                    new[] { Parametro("@A", ahora), Parametro("@Id", id) });
                SellarFila(Tabla, id);
            }
            return 0;
        });

        public int ContarDesde(int usuarioId, DateTime desde) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM RecuperacionClave WHERE UsuarioId = @U AND FechaCreacion >= @D",
            new[] { Parametro("@U", usuarioId), Parametro("@D", desde) }));
    }
}
