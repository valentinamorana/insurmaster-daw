using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Cliente : BaseDAL
    {
        // Datos personales cifrados en el motor (ver BaseDAL.Cifrar/Descifrar). La
        // integridad (DVH/DVV) se calcula sobre el texto plano en el BO, asi que el
        // cifrado es transparente para el verificador.
        private static readonly string ColumnasSelect = @"
            Id, " + ColumnaDescifrada("Dni") + ", " + ColumnaDescifrada("Nombre") + ", "
            + ColumnaDescifrada("Apellido") + @", FechaNacimiento, "
            + ColumnaDescifrada("Email") + ", " + ColumnaDescifrada("Telefono") + ", "
            + ColumnaDescifrada("Direccion") + ", " + ColumnaDescifrada("CodigoPostal") + @",
            AntecedentesNegativos, CantidadSiniestros, Validado, RequiereAprobacionEspecial,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        public List<Cliente> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Cliente "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ")
                    + "ORDER BY Apellido, Nombre";
            var tabla = Leer(sql);
            var lista = new List<Cliente>();
            foreach (DataRow row in tabla.Rows) lista.Add(Mapear(row));
            return lista;
        }

        public Cliente ObtenerPorId(int id)
        {
            var sql = "SELECT " + ColumnasSelect + " FROM Cliente WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public Cliente ObtenerPorDni(string dni)
        {
            // ENCRYPTBYKEY usa un vector aleatorio por valor: el mismo DNI cifrado dos
            // veces da distinto, asi que no se puede comparar cifrado contra cifrado.
            // Se busca por DniHash (determinista, con indice UNIQUE). El hash se calcula
            // una vez en una variable para que el motor haga un seek por el indice.
            var sql = "DECLARE @Hash VARBINARY(32) = dbo.fn_HashDni(@Dni); "
                    + "SELECT " + ColumnasSelect + " FROM Cliente WHERE DniHash = @Hash";
            var tabla = Leer(sql, new[] { Parametro("@Dni", dni) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Cliente cliente)
        {
            var sql = @"
                INSERT INTO Cliente
                    (Dni, DniHash, Nombre, Apellido, FechaNacimiento, Email, Telefono, Direccion, CodigoPostal,
                     AntecedentesNegativos, CantidadSiniestros, Validado, RequiereAprobacionEspecial,
                     FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (" + Cifrar("@Dni") + ", dbo.fn_HashDni(@Dni), " + Cifrar("@Nombre") + ", " + Cifrar("@Apellido") + @", @FechaNacimiento,
                        " + Cifrar("@Email") + ", " + Cifrar("@Telefono") + ", " + Cifrar("@Direccion") + ", " + Cifrar("@CodigoPostal") + @",
                        @Antecedentes, @Siniestros, @Validado, @AprobEspecial,
                        @FechaCreacion, @CreadoPor, 1, @DVH)";
            var id = (int)EscribirEscalar(sql, ParametrosCliente(cliente, incluirId: false, esAlta: true));
            cliente.Id = id;
            return id;
        }

        public void Modificar(Cliente cliente)
        {
            var sql = @"
                UPDATE Cliente SET
                    Dni = " + Cifrar("@Dni") + ", DniHash = dbo.fn_HashDni(@Dni), Nombre = " + Cifrar("@Nombre") + ", Apellido = " + Cifrar("@Apellido") + @",
                    FechaNacimiento = @FechaNacimiento,
                    Email = " + Cifrar("@Email") + ", Telefono = " + Cifrar("@Telefono") + @",
                    Direccion = " + Cifrar("@Direccion") + ", CodigoPostal = " + Cifrar("@CodigoPostal") + @",
                    AntecedentesNegativos = @Antecedentes, CantidadSiniestros = @Siniestros,
                    Validado = @Validado, RequiereAprobacionEspecial = @AprobEspecial,
                    DVH = @DVH,
                    FechaModificacion = @FechaModificacion, ModificadoPor = @ModificadoPor
                WHERE Id = @Id";
            Escribir(sql, ParametrosCliente(cliente, incluirId: true, esAlta: false));
        }

        // Vuelve a habilitar un cliente dado de baja. El resto de la fila (y su DVH)
        // lo escribe Modificar a continuacion.
        public void Reactivar(int id)
        {
            Escribir("UPDATE Cliente SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
        }

        public void Baja(int id, int? usuarioBaja, string dvh)
        {
            var sql = @"UPDATE Cliente SET Activo = 0, DVH = @DVH,
                                            FechaModificacion = @Fecha,
                                            ModificadoPor = @Usuario
                        WHERE Id = @Id";
            Escribir(sql, new[]
            {
                Parametro("@Id", id),
                Parametro("@DVH", (object)dvh ?? DBNull.Value),
                Parametro("@Fecha", DateTime.Now),
                Parametro("@Usuario", (object)usuarioBaja ?? DBNull.Value)
            });
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Cliente SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        // Clientes cuyo DniHash no corresponde a su DNI (o falta): lo usa la verificacion
        // de integridad, porque DniHash no forma parte del DVH.
        public List<int> ListarIdsConDniHashInvalido()
        {
            var tabla = Leer("SELECT Id FROM Cliente WHERE DniHash IS NULL OR DniHash <> ISNULL(dbo.fn_HashDni("
                             + Descifrar("Dni") + "), 0x) ORDER BY Id");
            var ids = new List<int>();
            foreach (DataRow r in tabla.Rows) ids.Add(Convert.ToInt32(r["Id"]));
            return ids;
        }

        // Recalcula DniHash de todos los clientes (RecalcularTodo del webmaster).
        public void RecalcularDniHash()
        {
            Escribir("UPDATE Cliente SET DniHash = dbo.fn_HashDni(" + Descifrar("Dni") + ") "
                     + "WHERE DniHash IS NULL OR DniHash <> ISNULL(dbo.fn_HashDni(" + Descifrar("Dni") + "), 0x)");
        }

        public List<string> ListarDVH(bool incluirInactivos = true)
        {
            var sql = "SELECT ISNULL(DVH, '') AS DVH FROM Cliente "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Id";
            var tabla = Leer(sql);
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        private static IEnumerable<SqlParameter> ParametrosCliente(Cliente c, bool incluirId, bool esAlta)
        {
            // Van en texto plano: el cifrado lo hace el motor en la misma sentencia.
            var ps = new List<SqlParameter>
            {
                Parametro("@Dni", c.Dni),
                Parametro("@Nombre", c.Nombre),
                Parametro("@Apellido", c.Apellido),
                Parametro("@FechaNacimiento", c.FechaNacimiento),
                Parametro("@Email", (object)c.Email ?? DBNull.Value),
                Parametro("@Telefono", (object)c.Telefono ?? DBNull.Value),
                Parametro("@Direccion", (object)c.Direccion ?? DBNull.Value),
                Parametro("@CodigoPostal", (object)c.CodigoPostal ?? DBNull.Value),
                Parametro("@Antecedentes", c.AntecedentesNegativos),
                Parametro("@Siniestros", c.CantidadSiniestros),
                Parametro("@Validado", c.Validado),
                Parametro("@AprobEspecial", c.RequiereAprobacionEspecial),
                Parametro("@DVH", (object)c.DVH ?? DBNull.Value)
            };
            if (esAlta)
            {
                ps.Add(Parametro("@FechaCreacion", c.FechaCreacion));
                ps.Add(Parametro("@CreadoPor", (object)c.CreadoPor ?? DBNull.Value));
            }
            else
            {
                ps.Add(Parametro("@FechaModificacion", (object)c.FechaModificacion ?? DateTime.Now));
                ps.Add(Parametro("@ModificadoPor", (object)c.ModificadoPor ?? DBNull.Value));
            }
            if (incluirId) ps.Add(Parametro("@Id", c.Id));
            return ps;
        }

        public Dictionary<string, int> ConteoPorZona()
        {
            // Se agrupa por el codigo postal ya descifrado en el motor: el cifrado es
            // aleatorio, agrupar por la columna cifrada daria un grupo por cliente.
            var sql = @"
                SELECT ISNULL(z.Zona, '(sin asignar)') AS Zona, COUNT(*) AS Total
                FROM (SELECT " + Descifrar("CodigoPostal") + @" AS Zona
                      FROM Cliente WHERE Activo = 1) z
                GROUP BY z.Zona";
            var tabla = Leer(sql);
            var res = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in tabla.Rows)
                res[(string)row["Zona"]] = Convert.ToInt32(row["Total"]);
            return res;
        }

        internal static Cliente Mapear(DataRow row)
        {
            return new Cliente
            {
                Id = Convert.ToInt32(row["Id"]),
                Dni = row["Dni"].ToString(),
                Nombre = row["Nombre"].ToString(),
                Apellido = row["Apellido"].ToString(),
                FechaNacimiento = Convert.ToDateTime(row["FechaNacimiento"]),
                Email = row["Email"] == DBNull.Value ? null : row["Email"].ToString(),
                Telefono = row["Telefono"] == DBNull.Value ? null : row["Telefono"].ToString(),
                Direccion = row["Direccion"] == DBNull.Value ? null : row["Direccion"].ToString(),
                CodigoPostal = row["CodigoPostal"] == DBNull.Value ? null : row["CodigoPostal"].ToString(),
                AntecedentesNegativos = Convert.ToBoolean(row["AntecedentesNegativos"]),
                CantidadSiniestros = Convert.ToInt32(row["CantidadSiniestros"]),
                Validado = Convert.ToBoolean(row["Validado"]),
                RequiereAprobacionEspecial = Convert.ToBoolean(row["RequiereAprobacionEspecial"]),
                FechaCreacion = Convert.ToDateTime(row["FechaCreacion"]),
                FechaModificacion = row["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["FechaModificacion"]),
                CreadoPor = row["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["CreadoPor"]),
                ModificadoPor = row["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["ModificadoPor"]),
                Activo = Convert.ToBoolean(row["Activo"]),
                DVH = row["DVH"] == DBNull.Value ? null : row["DVH"].ToString()
            };
        }
    }
}
