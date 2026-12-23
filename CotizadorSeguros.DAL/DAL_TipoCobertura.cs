using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_TipoCobertura : BaseDAL
    {
        private const string Tabla = "TipoCobertura";

        private static readonly string Cols = @"
            Id, Nombre, Tipo, PorcentajePrima, MontoFijo, Franquicia, LimiteCobertura,
            SumaAsegurada, PrimaBase, " + ColumnaDescifrada("Descripcion") + @",
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<TipoCobertura> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM TipoCobertura "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Nombre";
            var tabla = Leer(sql);
            var lista = new List<TipoCobertura>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public TipoCobertura ObtenerPorId(int id)
        {
            var sql = "SELECT " + Cols + " FROM TipoCobertura WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(TipoCobertura t) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO TipoCobertura
                    (Nombre, Tipo, PorcentajePrima, MontoFijo, Franquicia, LimiteCobertura,
                     SumaAsegurada, PrimaBase, Descripcion,
                     FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Nombre, @Tipo, @PorcPrima, @MFijo, @Franq, @Limite, @SumaA, @Prima, " + Cifrar("@Desc") + @", @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, P(t, false, true));
            t.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(TipoCobertura t) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE TipoCobertura SET
                    Nombre = @Nombre, Tipo = @Tipo, PorcentajePrima = @PorcPrima,
                    MontoFijo = @MFijo, Franquicia = @Franq, LimiteCobertura = @Limite,
                    SumaAsegurada = @SumaA, PrimaBase = @Prima, Descripcion = " + Cifrar("@Desc") + @",
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            EscribirFila(Tabla, t.Id, sql, P(t, true, false));
            SellarFila(Tabla, t.Id);
        });

        // Vuelve a habilitar una fila dada de baja (el alta con el mismo nombre / codigo
        // la reutiliza: la base no admite dos filas iguales aunque una este inactiva).
        public void Reactivar(int id) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE TipoCobertura SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
            SellarFila(Tabla, id);
        });

        public void Baja(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE TipoCobertura SET Activo = 0, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[] {
                    Parametro("@Id", id),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value)
                });
            SellarFila(Tabla, id);
        });

        private static IEnumerable<SqlParameter> P(TipoCobertura t, bool incluirId, bool esAlta)
        {
            var ps = new List<SqlParameter>
            {
                Parametro("@Nombre", t.Nombre),
                Parametro("@Tipo", (int)t.Tipo),
                Parametro("@PorcPrima", t.PorcentajePrima),
                Parametro("@MFijo", (object)t.MontoFijo ?? DBNull.Value),
                Parametro("@Franq", (object)t.Franquicia ?? DBNull.Value),
                Parametro("@Limite", (object)t.LimiteCobertura ?? DBNull.Value),
                Parametro("@SumaA", t.SumaAsegurada),
                Parametro("@Prima", t.PrimaBase),
                Parametro("@Desc", (object)t.Descripcion ?? DBNull.Value)
            };
            if (esAlta)
            {
                ps.Add(Parametro("@FC", t.FechaCreacion));
                ps.Add(Parametro("@CP", (object)t.CreadoPor ?? DBNull.Value));
            }
            else
            {
                ps.Add(Parametro("@FM", (object)t.FechaModificacion ?? DateTime.Now));
                ps.Add(Parametro("@MP", (object)t.ModificadoPor ?? DBNull.Value));
            }
            if (incluirId) ps.Add(Parametro("@Id", t.Id));
            return ps;
        }

        internal static TipoCobertura Mapear(DataRow r)
        {
            return new TipoCobertura
            {
                Id = Convert.ToInt32(r["Id"]),
                Nombre = r["Nombre"].ToString(),
                Tipo = (CategoriaCobertura)Convert.ToInt32(r["Tipo"]),
                PorcentajePrima = Convert.ToDecimal(r["PorcentajePrima"]),
                MontoFijo = r["MontoFijo"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["MontoFijo"]),
                Franquicia = r["Franquicia"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["Franquicia"]),
                LimiteCobertura = r["LimiteCobertura"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["LimiteCobertura"]),
                SumaAsegurada = Convert.ToDecimal(r["SumaAsegurada"]),
                PrimaBase = Convert.ToDecimal(r["PrimaBase"]),
                Descripcion = r["Descripcion"] == DBNull.Value ? null : r["Descripcion"].ToString(),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]),
                Activo = Convert.ToBoolean(r["Activo"])
            };
        }
    }
}
