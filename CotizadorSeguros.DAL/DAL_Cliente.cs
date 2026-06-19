using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Cliente : BaseDAL
    {
        private const string ColumnasSelect = @"
            Id, Dni, Nombre, Apellido, FechaNacimiento, Email, Telefono, Direccion, CodigoPostal,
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
            // Dni se guarda cifrado determinista: ciframos el valor buscado para igualar.
            var sql = "SELECT " + ColumnasSelect + " FROM Cliente WHERE Dni = @Dni";
            var tabla = Leer(sql, new[] { Parametro("@Dni", CifradoAes.CifrarDeterminista(dni)) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(Cliente cliente)
        {
            var sql = @"
                INSERT INTO Cliente
                    (Dni, Nombre, Apellido, FechaNacimiento, Email, Telefono, Direccion, CodigoPostal,
                     AntecedentesNegativos, CantidadSiniestros, Validado, RequiereAprobacionEspecial,
                     FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (@Dni, @Nombre, @Apellido, @FechaNacimiento, @Email, @Telefono, @Direccion, @CodigoPostal,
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
                    Dni = @Dni, Nombre = @Nombre, Apellido = @Apellido, FechaNacimiento = @FechaNacimiento,
                    Email = @Email, Telefono = @Telefono, Direccion = @Direccion, CodigoPostal = @CodigoPostal,
                    AntecedentesNegativos = @Antecedentes, CantidadSiniestros = @Siniestros,
                    Validado = @Validado, RequiereAprobacionEspecial = @AprobEspecial,
                    DVH = @DVH,
                    FechaModificacion = @FechaModificacion, ModificadoPor = @ModificadoPor
                WHERE Id = @Id";
            Escribir(sql, ParametrosCliente(cliente, incluirId: true, esAlta: false));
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
            // Datos sensibles cifrados con AES at-rest. Determinista en Dni y CodigoPostal
            // para preservar la busqueda por DNI y el GROUP BY de zonas; IV aleatorio en
            // el resto. La integridad (DVH/DVV) se calcula sobre el texto plano en el BO,
            // asi que el cifrado es transparente para el verificador.
            var ps = new List<SqlParameter>
            {
                Parametro("@Dni", CifradoAes.CifrarDeterminista(c.Dni)),
                Parametro("@Nombre", CifradoAes.Cifrar(c.Nombre)),
                Parametro("@Apellido", CifradoAes.Cifrar(c.Apellido)),
                Parametro("@FechaNacimiento", c.FechaNacimiento),
                Parametro("@Email", (object)CifradoAes.Cifrar(c.Email) ?? DBNull.Value),
                Parametro("@Telefono", (object)CifradoAes.Cifrar(c.Telefono) ?? DBNull.Value),
                Parametro("@Direccion", (object)CifradoAes.Cifrar(c.Direccion) ?? DBNull.Value),
                Parametro("@CodigoPostal", (object)CifradoAes.CifrarDeterminista(c.CodigoPostal) ?? DBNull.Value),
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
            var sql = @"
                SELECT ISNULL(CodigoPostal, '(sin asignar)') AS Zona, COUNT(*) AS Total
                FROM Cliente
                WHERE Activo = 1
                GROUP BY CodigoPostal";
            var tabla = Leer(sql);
            // CodigoPostal viene cifrado determinista: la clave del GROUP BY es el cifrado,
            // hay que descifrarla para que coincida con las claves de zona (CABA, GBA, ...).
            // El literal '(sin asignar)' no tiene prefijo y Descifrar lo deja igual.
            var res = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in tabla.Rows)
                res[CifradoAes.Descifrar((string)row["Zona"])] = Convert.ToInt32(row["Total"]);
            return res;
        }

        internal static Cliente Mapear(DataRow row)
        {
            return new Cliente
            {
                Id = Convert.ToInt32(row["Id"]),
                Dni = CifradoAes.Descifrar(row["Dni"].ToString()),
                Nombre = CifradoAes.Descifrar(row["Nombre"].ToString()),
                Apellido = CifradoAes.Descifrar(row["Apellido"].ToString()),
                FechaNacimiento = Convert.ToDateTime(row["FechaNacimiento"]),
                Email = row["Email"] == DBNull.Value ? null : CifradoAes.Descifrar(row["Email"].ToString()),
                Telefono = row["Telefono"] == DBNull.Value ? null : CifradoAes.Descifrar(row["Telefono"].ToString()),
                Direccion = row["Direccion"] == DBNull.Value ? null : CifradoAes.Descifrar(row["Direccion"].ToString()),
                CodigoPostal = row["CodigoPostal"] == DBNull.Value ? null : CifradoAes.Descifrar(row["CodigoPostal"].ToString()),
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
