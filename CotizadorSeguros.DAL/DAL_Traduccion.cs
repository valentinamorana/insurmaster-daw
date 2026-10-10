using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Traduccion : BaseDAL
    {
        private const string Tabla = "Traduccion";

        private const string Cols = @"
            Id, IdiomaId, Clave, Texto, Modulo,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor";

        public List<Traduccion> ListarPorIdioma(int idiomaId)
        {
            var tabla = Leer("SELECT " + Cols + " FROM Traduccion WHERE IdiomaId = @IdiomaId ORDER BY Modulo, Clave",
                new[] { Parametro("@IdiomaId", idiomaId) });
            var lista = new List<Traduccion>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public Traduccion ObtenerPorId(int id)
        {
            var tabla = Leer("SELECT " + Cols + " FROM Traduccion WHERE Id = @Id", new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public Traduccion Obtener(int idiomaId, string clave)
        {
            var tabla = Leer("SELECT " + Cols + " FROM Traduccion WHERE IdiomaId = @IdiomaId AND Clave = @Clave",
                new[] { Parametro("@IdiomaId", idiomaId), Parametro("@Clave", clave, SqlDbType.NVarChar, 100) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        // Clave -> Texto de un idioma completo. Es lo que cachea el BO y lo que
        // recorren las paginas al traducirse.
        public Dictionary<string, string> Diccionario(int idiomaId)
        {
            var tabla = Leer("SELECT Clave, Texto FROM Traduccion WHERE IdiomaId = @IdiomaId",
                new[] { Parametro("@IdiomaId", idiomaId) });
            var dicc = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (DataRow r in tabla.Rows) dicc[r["Clave"].ToString()] = r["Texto"].ToString();
            return dicc;
        }

        public HashSet<string> ListarClaves(int idiomaId)
        {
            var tabla = Leer("SELECT Clave FROM Traduccion WHERE IdiomaId = @IdiomaId",
                new[] { Parametro("@IdiomaId", idiomaId) });
            var claves = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataRow r in tabla.Rows) claves.Add(r["Clave"].ToString());
            return claves;
        }

        public List<string> ListarModulos()
        {
            var tabla = Leer("SELECT DISTINCT Modulo FROM Traduccion WHERE Modulo IS NOT NULL ORDER BY Modulo");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["Modulo"].ToString());
            return lista;
        }

        public int Alta(Traduccion t) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO Traduccion (IdiomaId, Clave, Texto, Modulo, FechaCreacion, CreadoPor)
                OUTPUT INSERTED.Id
                VALUES (@IdiomaId, @Clave, @Texto, @Modulo, @FC, @CP)";
            var id = (int)EscribirEscalar(sql, new[] {
                Parametro("@IdiomaId", t.IdiomaId),
                Parametro("@Clave", t.Clave, SqlDbType.NVarChar, 100),
                Parametro("@Texto", t.Texto, SqlDbType.NVarChar, 500),
                Parametro("@Modulo", t.Modulo, SqlDbType.NVarChar, 50),
                Parametro("@FC", t.FechaCreacion),
                Parametro("@CP", (object)t.CreadoPor ?? DBNull.Value)
            });
            t.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        // Inserta de a lotes (una sentencia multi-VALUES por cada 200 filas). Lo
        // usan el seed y la copia de traducciones al crear un idioma: son
        // cientos de filas y la base esta en otra maquina.
        public void AltaVarias(IEnumerable<Traduccion> traducciones) => EscribirSellado(Tabla, () =>
        {
            const int lote = 200;
            var pendientes = new List<Traduccion>(traducciones);
            for (var desde = 0; desde < pendientes.Count; desde += lote)
            {
                var filas = pendientes.GetRange(desde, Math.Min(lote, pendientes.Count - desde));
                var valores = new List<string>(filas.Count);
                var parametros = new List<System.Data.SqlClient.SqlParameter>(filas.Count * 6);
                for (var n = 0; n < filas.Count; n++)
                {
                    var t = filas[n];
                    valores.Add($"(@I{n}, @C{n}, @T{n}, @M{n}, @F{n}, @U{n})");
                    parametros.Add(Parametro("@I" + n, t.IdiomaId));
                    parametros.Add(Parametro("@C" + n, t.Clave, SqlDbType.NVarChar, 100));
                    parametros.Add(Parametro("@T" + n, t.Texto, SqlDbType.NVarChar, 500));
                    parametros.Add(Parametro("@M" + n, t.Modulo, SqlDbType.NVarChar, 50));
                    parametros.Add(Parametro("@F" + n, t.FechaCreacion));
                    parametros.Add(Parametro("@U" + n, (object)t.CreadoPor ?? DBNull.Value));
                }
                var insertadas = Leer("INSERT INTO Traduccion (IdiomaId, Clave, Texto, Modulo, FechaCreacion, CreadoPor) "
                         + "OUTPUT INSERTED.Id VALUES " + string.Join(", ", valores), parametros);
                var ids = new List<int>(insertadas.Rows.Count);
                foreach (DataRow r in insertadas.Rows) ids.Add(Convert.ToInt32(r["Id"]));
                SellarIds(Tabla, ids);
            }
        });

        public void Modificar(Traduccion t) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE Traduccion SET
                    Clave = @Clave, Texto = @Texto, Modulo = @Modulo,
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            Escribir(sql, new[] {
                Parametro("@Clave", t.Clave, SqlDbType.NVarChar, 100),
                Parametro("@Texto", t.Texto, SqlDbType.NVarChar, 500),
                Parametro("@Modulo", t.Modulo, SqlDbType.NVarChar, 50),
                Parametro("@FM", (object)t.FechaModificacion ?? DateTime.Now),
                Parametro("@MP", (object)t.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", t.Id)
            });
            SellarFila(Tabla, t.Id);
        });

        // Al borrar no hay fila que sellar, pero el DVV de la tabla cambia.
        public void Eliminar(int id) => EscribirSellado(Tabla, () =>
        {
            Escribir("DELETE FROM Traduccion WHERE Id = @Id", new[] { Parametro("@Id", id) });
            RecalcularDVV(Tabla);
        });

        public void EliminarPorIdioma(int idiomaId) => EscribirSellado(Tabla, () =>
        {
            Escribir("DELETE FROM Traduccion WHERE IdiomaId = @IdiomaId", new[] { Parametro("@IdiomaId", idiomaId) });
            RecalcularDVV(Tabla);
        });

        internal static Traduccion Mapear(DataRow r)
        {
            return new Traduccion
            {
                Id = Convert.ToInt32(r["Id"]),
                IdiomaId = Convert.ToInt32(r["IdiomaId"]),
                Clave = r["Clave"].ToString(),
                Texto = r["Texto"].ToString(),
                Modulo = r["Modulo"] == DBNull.Value ? null : r["Modulo"].ToString(),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"])
            };
        }
    }
}
