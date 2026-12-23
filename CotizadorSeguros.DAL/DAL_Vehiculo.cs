using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Vehiculo : BaseDAL
    {
        private static readonly string ColumnasSelect = @"
            Id, ClienteId, Patente, Marca, Modelo, AnioFabricacion, "
            + ColumnaDescifrada("NumeroMotor") + ", " + ColumnaDescifrada("NumeroChasis") + @",
            TipoVehiculo, ValorMercado, ValorAsegurado, Validado,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        public List<Vehiculo> ListarPorCliente(int clienteId)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Vehiculo WHERE ClienteId = @C AND Activo = 1 ORDER BY Patente";
            var tabla = Leer(sql, new[] { Parametro("@C", clienteId) });
            var lista = new List<Vehiculo>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public List<Vehiculo> Listar(bool incluirInactivos = true)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Vehiculo "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Id";
            var tabla = Leer(sql);
            var lista = new List<Vehiculo>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public Vehiculo ObtenerPorId(int id)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Vehiculo WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public Vehiculo ObtenerPorPatente(string patente)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Vehiculo WHERE Patente = @P";
            var tabla = Leer(sql, new[] { Parametro("@P", patente) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Vehiculo v)
        {
            var sql = @"
                INSERT INTO Vehiculo
                    (ClienteId, Patente, Marca, Modelo, AnioFabricacion, NumeroMotor, NumeroChasis,
                     TipoVehiculo, ValorMercado, ValorAsegurado, Validado,
                     FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (@ClienteId, @Patente, @Marca, @Modelo, @Anio, " + Cifrar("@NMotor") + ", " + Cifrar("@NChasis") + @",
                        @TipoVehiculo, @ValorMercado, @ValorAsegurado, @Validado,
                        @FechaCreacion, @CreadoPor, 1, @DVH)";
            var id = (int)EscribirEscalar(sql, Parametros(v, false, true));
            v.Id = id;
            return id;
        }

        public void Modificar(Vehiculo v)
        {
            var sql = @"
                UPDATE Vehiculo SET
                    ClienteId = @ClienteId, Patente = @Patente, Marca = @Marca, Modelo = @Modelo,
                    AnioFabricacion = @Anio, NumeroMotor = " + Cifrar("@NMotor") + ", NumeroChasis = " + Cifrar("@NChasis") + @",
                    TipoVehiculo = @TipoVehiculo, ValorMercado = @ValorMercado, ValorAsegurado = @ValorAsegurado,
                    Validado = @Validado, DVH = @DVH,
                    FechaModificacion = @FechaModificacion, ModificadoPor = @ModificadoPor
                WHERE Id = @Id";
            EscribirFila("Vehiculo", v.Id, sql, Parametros(v, true, false));
        }

        public void Reactivar(int id)
        {
            EscribirFila("Vehiculo", id, "UPDATE Vehiculo SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
        }

        public void Baja(int id, int? usuarioBaja, string dvh)
        {
            var sql = @"UPDATE Vehiculo SET Activo = 0, DVH = @DVH,
                                            FechaModificacion = @F, ModificadoPor = @U
                        WHERE Id = @Id";
            EscribirFila("Vehiculo", id, sql, new[]
            {
                Parametro("@Id", id),
                Parametro("@DVH", (object)dvh ?? DBNull.Value),
                Parametro("@F", DateTime.Now),
                Parametro("@U", (object)usuarioBaja ?? DBNull.Value)
            });
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Vehiculo SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        public List<string> ListarDVH()
        {
            var tabla = Leer("SELECT ISNULL(DVH, '') AS DVH FROM Vehiculo ORDER BY Id");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        private static IEnumerable<SqlParameter> Parametros(Vehiculo v, bool incluirId, bool esAlta)
        {
            var ps = new List<SqlParameter>
            {
                Parametro("@ClienteId", v.ClienteId),
                Parametro("@Patente", v.Patente),
                Parametro("@Marca", v.Marca),
                Parametro("@Modelo", v.Modelo),
                Parametro("@Anio", v.AnioFabricacion),
                Parametro("@NMotor", (object)v.NumeroMotor ?? DBNull.Value),
                Parametro("@NChasis", (object)v.NumeroChasis ?? DBNull.Value),
                Parametro("@TipoVehiculo", v.TipoVehiculo ?? "SEDAN"),
                Parametro("@ValorMercado", (object)v.ValorMercado ?? DBNull.Value),
                Parametro("@ValorAsegurado", (object)v.ValorAsegurado ?? DBNull.Value),
                Parametro("@Validado", v.Validado),
                Parametro("@DVH", (object)v.DVH ?? DBNull.Value)
            };
            if (esAlta)
            {
                ps.Add(Parametro("@FechaCreacion", v.FechaCreacion));
                ps.Add(Parametro("@CreadoPor", (object)v.CreadoPor ?? DBNull.Value));
            }
            else
            {
                ps.Add(Parametro("@FechaModificacion", (object)v.FechaModificacion ?? DateTime.Now));
                ps.Add(Parametro("@ModificadoPor", (object)v.ModificadoPor ?? DBNull.Value));
            }
            if (incluirId) ps.Add(Parametro("@Id", v.Id));
            return ps;
        }

        internal static Vehiculo Mapear(DataRow r)
        {
            return new Vehiculo
            {
                Id = Convert.ToInt32(r["Id"]),
                ClienteId = Convert.ToInt32(r["ClienteId"]),
                Patente = r["Patente"].ToString(),
                Marca = r["Marca"].ToString(),
                Modelo = r["Modelo"].ToString(),
                AnioFabricacion = Convert.ToInt32(r["AnioFabricacion"]),
                NumeroMotor = r["NumeroMotor"] == DBNull.Value ? null : r["NumeroMotor"].ToString(),
                NumeroChasis = r["NumeroChasis"] == DBNull.Value ? null : r["NumeroChasis"].ToString(),
                TipoVehiculo = r["TipoVehiculo"].ToString(),
                ValorMercado = r["ValorMercado"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["ValorMercado"]),
                ValorAsegurado = r["ValorAsegurado"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["ValorAsegurado"]),
                Validado = Convert.ToBoolean(r["Validado"]),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]),
                Activo = Convert.ToBoolean(r["Activo"]),
                DVH = r.Table.Columns.Contains("DVH") && r["DVH"] != DBNull.Value ? r["DVH"].ToString() : null
            };
        }
    }
}
