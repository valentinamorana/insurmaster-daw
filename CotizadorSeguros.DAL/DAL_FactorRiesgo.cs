using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_FactorRiesgo : BaseDAL
    {
        private const string Tabla = "FactorRiesgo";

        private static readonly string Cols = @"
            Id, Tipo, Clave, Multiplicador, " + ColumnaDescifrada("Descripcion") + @",
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<FactorRiesgo> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM FactorRiesgo "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Tipo, Clave";
            var tabla = Leer(sql);
            var lista = new List<FactorRiesgo>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public List<FactorRiesgo> ListarPorTipo(TipoFactor tipo)
        {
            var sql = "SELECT " + Cols + " FROM FactorRiesgo WHERE Tipo = @T AND Activo = 1 ORDER BY Clave";
            var tabla = Leer(sql, new[] { Parametro("@T", (int)tipo) });
            var lista = new List<FactorRiesgo>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public FactorRiesgo Buscar(TipoFactor tipo, string clave)
        {
            var sql = "SELECT " + Cols + " FROM FactorRiesgo WHERE Tipo = @T AND Clave = @C AND Activo = 1";
            var tabla = Leer(sql, new[] { Parametro("@T", (int)tipo), Parametro("@C", clave) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public FactorRiesgo ObtenerPorId(int id)
        {
            var sql = "SELECT " + Cols + " FROM FactorRiesgo WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(FactorRiesgo f) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO FactorRiesgo (Tipo, Clave, Multiplicador, Descripcion, FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Tipo, @Clave, @Mult, " + Cifrar("@Desc") + @", @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@Tipo", (int)f.Tipo),
                Parametro("@Clave", f.Clave),
                Parametro("@Mult", f.Multiplicador),
                Parametro("@Desc", (object)f.Descripcion ?? DBNull.Value),
                Parametro("@FC", f.FechaCreacion),
                Parametro("@CP", (object)f.CreadoPor ?? DBNull.Value)
            });
            f.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(FactorRiesgo f) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE FactorRiesgo SET
                    Tipo = @Tipo, Clave = @Clave, Multiplicador = @Mult, Descripcion = " + Cifrar("@Desc") + @",
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            EscribirFila(Tabla, f.Id, sql, new[]
            {
                Parametro("@Tipo", (int)f.Tipo),
                Parametro("@Clave", f.Clave),
                Parametro("@Mult", f.Multiplicador),
                Parametro("@Desc", (object)f.Descripcion ?? DBNull.Value),
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)f.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", f.Id)
            });
            SellarFila(Tabla, f.Id);
        });

        // Vuelve a habilitar una fila dada de baja (el alta con el mismo nombre / codigo
        // la reutiliza: la base no admite dos filas iguales aunque una este inactiva).
        public void Reactivar(int id) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE FactorRiesgo SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
            SellarFila(Tabla, id);
        });

        public void Baja(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE FactorRiesgo SET Activo = 0, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[] { Parametro("@Id", id), Parametro("@F", DateTime.Now), Parametro("@U", (object)usuario ?? DBNull.Value) });
            SellarFila(Tabla, id);
        });

        internal static FactorRiesgo Mapear(DataRow r)
        {
            return new FactorRiesgo
            {
                Id = Convert.ToInt32(r["Id"]),
                Tipo = (TipoFactor)Convert.ToInt32(r["Tipo"]),
                Clave = r["Clave"].ToString(),
                Multiplicador = Convert.ToDecimal(r["Multiplicador"]),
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
