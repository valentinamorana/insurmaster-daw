using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Descuento : BaseDAL
    {
        private const string Tabla = "Descuento";

        private static readonly string Cols = @"
            Id, Codigo, Nombre, Tipo, Valor, ValorExtra, MontoMinimo,
            FechaInicioVigencia, FechaFinVigencia, RequiereAprobacion, "
            + ColumnaDescifrada("Descripcion") + @",
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<Descuento> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Descuento "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Codigo";
            var tabla = Leer(sql);
            var lista = new List<Descuento>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public List<Descuento> ListarVigentes()
        {
            var sql = @"SELECT " + Cols + @" FROM Descuento
                        WHERE Activo = 1
                          AND (FechaInicioVigencia IS NULL OR FechaInicioVigencia <= @Hoy)
                          AND (FechaFinVigencia    IS NULL OR FechaFinVigencia    >= @Hoy)
                        ORDER BY Codigo";
            var tabla = Leer(sql, new[] { Parametro("@Hoy", DateTime.Today) });
            var lista = new List<Descuento>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public Descuento ObtenerPorId(int id)
        {
            var sql = "SELECT " + Cols + " FROM Descuento WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Descuento d) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO Descuento
                    (Codigo, Nombre, Tipo, Valor, ValorExtra, MontoMinimo,
                     FechaInicioVigencia, FechaFinVigencia, RequiereAprobacion, Descripcion,
                     FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Cod, @Nom, @Tipo, @Val, @VExt, @MMin, @FIni, @FFin, @ReqAp, " + Cifrar("@Desc") + @", @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, P(d, false, true));
            d.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(Descuento d) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                UPDATE Descuento SET
                    Codigo = @Cod, Nombre = @Nom, Tipo = @Tipo, Valor = @Val,
                    ValorExtra = @VExt, MontoMinimo = @MMin,
                    FechaInicioVigencia = @FIni, FechaFinVigencia = @FFin,
                    RequiereAprobacion = @ReqAp, Descripcion = " + Cifrar("@Desc") + @",
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            EscribirFila(Tabla, d.Id, sql, P(d, true, false));
            SellarFila(Tabla, d.Id);
        });

        // Vuelve a habilitar una fila dada de baja (el alta con el mismo nombre / codigo
        // la reutiliza: la base no admite dos filas iguales aunque una este inactiva).
        public void Reactivar(int id) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE Descuento SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
            SellarFila(Tabla, id);
        });

        public void Baja(int id, int? usuario) => EscribirSellado(Tabla, () =>
        {
            EscribirFila(Tabla, id, "UPDATE Descuento SET Activo = 0, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[] { Parametro("@Id", id), Parametro("@F", DateTime.Now), Parametro("@U", (object)usuario ?? DBNull.Value) });
            SellarFila(Tabla, id);
        });

        private static string TipoToDb(TipoDescuento t)
        {
            switch (t)
            {
                case TipoDescuento.Porcentaje: return "PORCENTAJE";
                case TipoDescuento.MontoFijo:  return "MONTO_FIJO";
                case TipoDescuento.Escalonado: return "ESCALONADO";
                default: throw new ArgumentException("TipoDescuento desconocido: " + t);
            }
        }

        private static TipoDescuento TipoFromDb(string s)
        {
            switch (s)
            {
                case "PORCENTAJE": return TipoDescuento.Porcentaje;
                case "MONTO_FIJO": return TipoDescuento.MontoFijo;
                case "ESCALONADO": return TipoDescuento.Escalonado;
                default: throw new ArgumentException("Tipo desconocido: " + s);
            }
        }

        private static IEnumerable<SqlParameter> P(Descuento d, bool incluirId, bool esAlta)
        {
            var ps = new List<SqlParameter>
            {
                Parametro("@Cod", d.Codigo),
                Parametro("@Nom", d.Nombre),
                Parametro("@Tipo", TipoToDb(d.Tipo)),
                Parametro("@Val", d.Valor),
                Parametro("@VExt", (object)d.ValorExtra ?? DBNull.Value),
                Parametro("@MMin", (object)d.MontoMinimo ?? DBNull.Value),
                Parametro("@FIni", (object)d.FechaInicioVigencia ?? DBNull.Value),
                Parametro("@FFin", (object)d.FechaFinVigencia ?? DBNull.Value),
                Parametro("@ReqAp", d.RequiereAprobacion),
                Parametro("@Desc", (object)d.Descripcion ?? DBNull.Value)
            };
            if (esAlta)
            {
                ps.Add(Parametro("@FC", d.FechaCreacion));
                ps.Add(Parametro("@CP", (object)d.CreadoPor ?? DBNull.Value));
            }
            else
            {
                ps.Add(Parametro("@FM", (object)d.FechaModificacion ?? DateTime.Now));
                ps.Add(Parametro("@MP", (object)d.ModificadoPor ?? DBNull.Value));
            }
            if (incluirId) ps.Add(Parametro("@Id", d.Id));
            return ps;
        }

        internal static Descuento Mapear(DataRow r)
        {
            return new Descuento
            {
                Id = Convert.ToInt32(r["Id"]),
                Codigo = r["Codigo"].ToString(),
                Nombre = r["Nombre"].ToString(),
                Tipo = TipoFromDb(r["Tipo"].ToString()),
                Valor = Convert.ToDecimal(r["Valor"]),
                ValorExtra = r["ValorExtra"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["ValorExtra"]),
                MontoMinimo = r["MontoMinimo"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["MontoMinimo"]),
                FechaInicioVigencia = r["FechaInicioVigencia"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaInicioVigencia"]),
                FechaFinVigencia = r["FechaFinVigencia"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaFinVigencia"]),
                RequiereAprobacion = Convert.ToBoolean(r["RequiereAprobacion"]),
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
