using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Doble factor (M-02): UsuarioDobleFactor (secreto TOTP cifrado) y
    // CodigoRecuperacion (hash de cada codigo de un solo uso). Las dos tablas estan
    // selladas con DVH generico. Cuando una operacion toca las dos, los locks se toman
    // siempre en el mismo orden: primero UsuarioDobleFactor.
    public class DAL_DobleFactor : BaseDAL
    {
        public const string TablaDobleFactor = "UsuarioDobleFactor";
        public const string TablaCodigos = "CodigoRecuperacion";

        public UsuarioDobleFactor Obtener(int usuarioId)
        {
            var t = Leer(@"SELECT Id, UsuarioId, " + Descifrar("Secreto") + @" AS Secreto, Confirmado,
                                  FechaAlta, FechaConfirmacion, UltimoPaso
                           FROM UsuarioDobleFactor WHERE UsuarioId = @U",
                new[] { Parametro("@U", usuarioId) });
            if (t.Rows.Count == 0) return null;
            var r = t.Rows[0];
            return new UsuarioDobleFactor
            {
                Id = (int)r["Id"],
                UsuarioId = (int)r["UsuarioId"],
                Secreto = r["Secreto"] as string,
                Confirmado = (bool)r["Confirmado"],
                FechaAlta = (DateTime)r["FechaAlta"],
                FechaConfirmacion = r["FechaConfirmacion"] == DBNull.Value ? (DateTime?)null : (DateTime)r["FechaConfirmacion"],
                UltimoPaso = r["UltimoPaso"] == DBNull.Value ? (long?)null : Convert.ToInt64(r["UltimoPaso"])
            };
        }

        // Usuarios con el doble factor confirmado (para la pantalla del webmaster).
        public HashSet<int> UsuariosConfirmados()
        {
            var t = Leer("SELECT UsuarioId FROM UsuarioDobleFactor WHERE Confirmado = 1");
            var ids = new HashSet<int>();
            foreach (DataRow r in t.Rows) ids.Add((int)r["UsuarioId"]);
            return ids;
        }

        // Alta pendiente de confirmacion. Si ya habia una sin confirmar, se deja la que
        // estaba (el QR no cambia al recargar la pagina). Devuelve el secreto vigente.
        public string CrearPendiente(int usuarioId, string secreto, DateTime ahora) => EscribirSellado(TablaDobleFactor, () =>
        {
            var existente = Obtener(usuarioId);
            if (existente != null) return existente.Confirmado ? null : existente.Secreto;
            var id = (int)EscribirEscalar(@"
                INSERT INTO UsuarioDobleFactor (UsuarioId, Secreto, Confirmado, FechaAlta)
                OUTPUT INSERTED.Id
                VALUES (@U, " + Cifrar("@S") + ", 0, @A)",
                new[]
                {
                    Parametro("@U", usuarioId), Parametro("@S", secreto, SqlDbType.NVarChar, 64), Parametro("@A", ahora)
                });
            SellarAlta(TablaDobleFactor, id);
            return secreto;
        });

        // Confirma el alta (el primer codigo fue valido) y deja los codigos de
        // recuperacion nuevos, en una transaccion.
        public bool Confirmar(int usuarioId, long paso, DateTime ahora, IEnumerable<string> hashesCodigos)
        {
            using (var uow = new UnidadDeTrabajo())
            {
                BloquearTabla(TablaDobleFactor, "Exclusive");
                BloquearTabla(TablaCodigos, "Exclusive");
                var sana = TablaSana(TablaDobleFactor);
                var t = Leer("SELECT Id FROM UsuarioDobleFactor WHERE UsuarioId = @U AND Confirmado = 0",
                    new[] { Parametro("@U", usuarioId) });
                if (t.Rows.Count == 0) return false;
                var id = (int)t.Rows[0]["Id"];
                Escribir("UPDATE UsuarioDobleFactor SET Confirmado = 1, FechaConfirmacion = @A, UltimoPaso = @P WHERE Id = @Id",
                    new[] { Parametro("@A", ahora), Parametro("@P", paso), Parametro("@Id", id) });
                SellarSinTapar(TablaDobleFactor, sana, "Id = @IdSellar", Parametro("@IdSellar", id));
                ReemplazarCodigos(usuarioId, hashesCodigos, ahora);
                uow.Confirmar();
                return true;
            }
        }

        // Acepta el periodo solo si es posterior al ultimo usado (atomico: dos pedidos
        // con el mismo codigo no pasan los dos).
        public bool RegistrarPaso(int usuarioId, long paso) => EscribirSellado(TablaDobleFactor, () =>
        {
            var t = Leer(@"SELECT Id FROM UsuarioDobleFactor
                           WHERE UsuarioId = @U AND Confirmado = 1 AND (UltimoPaso IS NULL OR UltimoPaso < @P)",
                new[] { Parametro("@U", usuarioId), Parametro("@P", paso) });
            if (t.Rows.Count == 0) return false;
            var id = (int)t.Rows[0]["Id"];
            var sana = TablaSana(TablaDobleFactor);
            Escribir("UPDATE UsuarioDobleFactor SET UltimoPaso = @P WHERE Id = @Id",
                new[] { Parametro("@P", paso), Parametro("@Id", id) });
            SellarSinTapar(TablaDobleFactor, sana, "Id = @IdSellar", Parametro("@IdSellar", id));
            return true;
        });

        // Reinicio (lo pide el webmaster): se borran el secreto y los codigos. En el
        // proximo login el usuario lo vuelve a dar de alta.
        public bool Eliminar(int usuarioId)
        {
            using (var uow = new UnidadDeTrabajo())
            {
                BloquearTabla(TablaDobleFactor, "Exclusive");
                BloquearTabla(TablaCodigos, "Exclusive");
                var codigosSana = TablaSana(TablaCodigos);
                var sana = TablaSana(TablaDobleFactor);
                var codigos = Escribir("DELETE FROM CodigoRecuperacion WHERE UsuarioId = @U", new[] { Parametro("@U", usuarioId) });
                var filas = Escribir("DELETE FROM UsuarioDobleFactor WHERE UsuarioId = @U", new[] { Parametro("@U", usuarioId) });
                if (codigos > 0) RecalcularDVVSinTapar(TablaCodigos, codigosSana);
                if (filas > 0) RecalcularDVVSinTapar(TablaDobleFactor, sana);
                uow.Confirmar();
                return filas > 0;
            }
        }

        // ---- Codigos de recuperacion ----

        // Dentro de una transaccion con el lock de CodigoRecuperacion tomado.
        private void ReemplazarCodigos(int usuarioId, IEnumerable<string> hashes, DateTime ahora)
        {
            var sana = TablaSana(TablaCodigos);
            if (Escribir("DELETE FROM CodigoRecuperacion WHERE UsuarioId = @U", new[] { Parametro("@U", usuarioId) }) > 0)
                RecalcularDVVSinTapar(TablaCodigos, sana);
            var ids = new List<int>();
            foreach (var hash in hashes)
            {
                ids.Add((int)EscribirEscalar(@"
                    INSERT INTO CodigoRecuperacion (UsuarioId, CodigoHash, FechaAlta)
                    OUTPUT INSERTED.Id VALUES (@U, @H, @A)",
                    new[] { Parametro("@U", usuarioId), Parametro("@H", hash, SqlDbType.NVarChar, 200), Parametro("@A", ahora) }));
            }
            SellarAltas(TablaCodigos, ids);
        }

        public List<CodigoRecuperacion> ListarCodigosSinUsar(int usuarioId)
        {
            var t = Leer("SELECT Id, UsuarioId, CodigoHash, UsadoEn FROM CodigoRecuperacion WHERE UsuarioId = @U AND UsadoEn IS NULL ORDER BY Id",
                new[] { Parametro("@U", usuarioId) });
            var lista = new List<CodigoRecuperacion>(t.Rows.Count);
            foreach (DataRow r in t.Rows)
                lista.Add(new CodigoRecuperacion { Id = (int)r["Id"], UsuarioId = (int)r["UsuarioId"], CodigoHash = (string)r["CodigoHash"] });
            return lista;
        }

        // Solo si no estaba usado: el mismo codigo no sirve dos veces.
        public bool MarcarCodigoUsado(int id, DateTime ahora) => EscribirSellado(TablaCodigos, () =>
        {
            var sana = TablaSana(TablaCodigos);
            var filas = Escribir("UPDATE CodigoRecuperacion SET UsadoEn = @A WHERE Id = @Id AND UsadoEn IS NULL",
                new[] { Parametro("@A", ahora), Parametro("@Id", id) });
            if (filas == 0) return false;
            SellarSinTapar(TablaCodigos, sana, "Id = @IdSellar", Parametro("@IdSellar", id));
            return true;
        });
    }
}
