using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Producto : BaseDAL
    {
        private const string Tabla = "Producto";

        private static readonly string Columnas = @"
            Id, Nombre, TipoSeguro, PrimaBase, EdadMinima, EdadMaxima, AnioMinimoVehiculo, "
            + ColumnaDescifrada("Descripcion") + @",
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<Producto> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Columnas + " FROM Producto "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Nombre";
            var tabla = Leer(sql);
            var lista = new List<Producto>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public Producto ObtenerPorId(int id)
        {
            var sql = "SELECT " + Columnas + " FROM Producto WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Producto p) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO Producto
                    (Nombre, TipoSeguro, PrimaBase, EdadMinima, EdadMaxima, AnioMinimoVehiculo,
                     Descripcion, FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Nombre, @Tipo, @Prima, @EdMin, @EdMax, @AnioMin, " + Cifrar("@Desc") + @", @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, ParametrosBase(p, false, true));
            p.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(Producto p) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE Producto SET
                    Nombre = @Nombre, TipoSeguro = @Tipo, PrimaBase = @Prima,
                    EdadMinima = @EdMin, EdadMaxima = @EdMax, AnioMinimoVehiculo = @AnioMin,
                    Descripcion = " + Cifrar("@Desc") + @", FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            EscribirFila(Tabla, p.Id, sql, ParametrosBase(p, true, false));
            SellarFila(Tabla, p.Id);
        });

        // Vuelve a habilitar una fila dada de baja (el alta con el mismo nombre / codigo
        // la reutiliza: la base no admite dos filas iguales aunque una este inactiva).
        public void Reactivar(int id) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE Producto SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
            SellarFila(Tabla, id);
        });

        public void Baja(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE Producto SET Activo = 0, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[] {
                    Parametro("@Id", id),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value)
                });
            SellarFila(Tabla, id);
        });

        private static IEnumerable<SqlParameter> ParametrosBase(Producto p, bool incluirId, bool esAlta)
        {
            var ps = new List<SqlParameter>
            {
                Parametro("@Nombre", p.Nombre),
                Parametro("@Tipo", p.TipoSeguro),
                Parametro("@Prima", p.PrimaBase),
                Parametro("@EdMin", p.EdadMinima),
                Parametro("@EdMax", p.EdadMaxima),
                Parametro("@AnioMin", p.AnioMinimoVehiculo),
                Parametro("@Desc", (object)p.Descripcion ?? DBNull.Value)
            };
            if (esAlta)
            {
                ps.Add(Parametro("@FC", p.FechaCreacion));
                ps.Add(Parametro("@CP", (object)p.CreadoPor ?? DBNull.Value));
            }
            else
            {
                ps.Add(Parametro("@FM", (object)p.FechaModificacion ?? DateTime.Now));
                ps.Add(Parametro("@MP", (object)p.ModificadoPor ?? DBNull.Value));
            }
            if (incluirId) ps.Add(Parametro("@Id", p.Id));
            return ps;
        }

        internal static Producto Mapear(DataRow r)
        {
            return new Producto
            {
                Id = Convert.ToInt32(r["Id"]),
                Nombre = r["Nombre"].ToString(),
                TipoSeguro = r["TipoSeguro"].ToString(),
                PrimaBase = Convert.ToDecimal(r["PrimaBase"]),
                EdadMinima = Convert.ToInt32(r["EdadMinima"]),
                EdadMaxima = Convert.ToInt32(r["EdadMaxima"]),
                AnioMinimoVehiculo = Convert.ToInt32(r["AnioMinimoVehiculo"]),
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
