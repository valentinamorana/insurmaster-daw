using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Idioma : BaseDAL
    {
        private const string Tabla = "Idioma";

        private const string Cols = @"
            Id, Codigo, Nombre, EsDefecto,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<Idioma> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Idioma "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ")
                    + "ORDER BY EsDefecto DESC, Nombre";
            var tabla = Leer(sql);
            var lista = new List<Idioma>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public Idioma ObtenerPorId(int id)
        {
            var tabla = Leer("SELECT " + Cols + " FROM Idioma WHERE Id = @Id", new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public Idioma ObtenerPorCodigo(string codigo)
        {
            var tabla = Leer("SELECT " + Cols + " FROM Idioma WHERE Codigo = @Codigo",
                new[] { Parametro("@Codigo", codigo, SqlDbType.NVarChar, 5) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public Idioma ObtenerDefecto()
        {
            var tabla = Leer("SELECT " + Cols + " FROM Idioma WHERE EsDefecto = 1 AND Activo = 1");
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Idioma i) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO Idioma (Codigo, Nombre, EsDefecto, FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Codigo, @Nombre, @EsDefecto, @FC, @CP, @Activo)";
            var id = (int)EscribirEscalar(sql, new[] {
                Parametro("@Codigo", i.Codigo, SqlDbType.NVarChar, 5),
                Parametro("@Nombre", i.Nombre, SqlDbType.NVarChar, 50),
                Parametro("@EsDefecto", i.EsDefecto),
                Parametro("@FC", i.FechaCreacion),
                Parametro("@CP", (object)i.CreadoPor ?? DBNull.Value),
                Parametro("@Activo", i.Activo)
            });
            i.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(Idioma i) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE Idioma SET
                    Codigo = @Codigo, Nombre = @Nombre, EsDefecto = @EsDefecto, Activo = @Activo,
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            Escribir(sql, new[] {
                Parametro("@Codigo", i.Codigo, SqlDbType.NVarChar, 5),
                Parametro("@Nombre", i.Nombre, SqlDbType.NVarChar, 50),
                Parametro("@EsDefecto", i.EsDefecto),
                Parametro("@Activo", i.Activo),
                Parametro("@FM", (object)i.FechaModificacion ?? DateTime.Now),
                Parametro("@MP", (object)i.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", i.Id)
            });
            SellarFila(Tabla, i.Id);
        });

        public void Baja(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            Escribir("UPDATE Idioma SET Activo = 0, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[] {
                    Parametro("@Id", id),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value)
                });
            SellarFila(Tabla, id);
        });

        // Un solo idioma puede ser el defecto: se apagan todos y se prende el
        // elegido en la misma transaccion.
        public void EstablecerDefecto(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            IniciarTransaccion();
            try
            {
                Escribir("UPDATE Idioma SET EsDefecto = 0 WHERE EsDefecto = 1");
                Escribir("UPDATE Idioma SET EsDefecto = 1, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                    new[] {
                        Parametro("@Id", id),
                        Parametro("@F", DateTime.Now),
                        Parametro("@U", (object)usuario ?? DBNull.Value)
                    });
                // Cambiaron dos filas como minimo (el defecto viejo y el nuevo).
                Sellar(Tabla, "1 = 1");
                Confirmar();
            }
            catch
            {
                Deshacer();
                throw;
            }
        });

        // Cantidad de traducciones (total, pendientes con "*") por idioma, para la grilla del ABM.
        public Dictionary<int, KeyValuePair<int, int>> ContarTraducciones()
        {
            var sql = @"
                SELECT IdiomaId,
                       COUNT(1) AS Total,
                       SUM(CASE WHEN RIGHT(Texto, 1) = @Marca THEN 1 ELSE 0 END) AS Pendientes
                FROM Traduccion
                GROUP BY IdiomaId";
            var tabla = Leer(sql, new[] { Parametro("@Marca", Traduccion.MarcaPendiente, SqlDbType.NVarChar, 1) });
            var res = new Dictionary<int, KeyValuePair<int, int>>();
            foreach (DataRow r in tabla.Rows)
                res[Convert.ToInt32(r["IdiomaId"])] =
                    new KeyValuePair<int, int>(Convert.ToInt32(r["Total"]), Convert.ToInt32(r["Pendientes"]));
            return res;
        }

        internal static Idioma Mapear(DataRow r)
        {
            return new Idioma
            {
                Id = Convert.ToInt32(r["Id"]),
                Codigo = r["Codigo"].ToString(),
                Nombre = r["Nombre"].ToString(),
                EsDefecto = Convert.ToBoolean(r["EsDefecto"]),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]),
                Activo = Convert.ToBoolean(r["Activo"])
            };
        }
    }
}
