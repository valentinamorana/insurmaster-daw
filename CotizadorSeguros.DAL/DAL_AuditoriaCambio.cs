using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Lectura del historial de cambios (M-05). Lo escribe BaseDAL.ConHistorial.
    public class DAL_AuditoriaCambio : BaseDAL
    {
        private static readonly string Select = @"
            SELECT a.Id, a.Tabla, a.RegistroId, a.Campo, " + ColumnaDescifrada("a.ValorAnterior") + ", " + ColumnaDescifrada("a.ValorNuevo") + @",
                   a.UsuarioId, a.Fecha, u.NombreUsuario
            FROM AuditoriaCambio a LEFT JOIN Usuario u ON u.Id = a.UsuarioId";

        public List<AuditoriaCambio> ListarDe(string tabla, int registroId, int maximo) =>
            Lista(Leer(Select.Replace("SELECT a.Id", "SELECT TOP (@M) a.Id") + " WHERE a.Tabla = @T AND a.RegistroId = @R ORDER BY a.Id DESC",
                new[] { Parametro("@M", maximo), Parametro("@T", tabla), Parametro("@R", registroId) }));

        public ResultadoCambios Listar(FiltroCambios f)
        {
            const string where = @" WHERE (@T IS NULL OR a.Tabla = @T) AND (@U IS NULL OR a.UsuarioId = @U)
                AND (@D IS NULL OR a.Fecha >= @D) AND (@H IS NULL OR a.Fecha < @H)";
            SqlParameter[] P() => new[]
            {
                Parametro("@T", string.IsNullOrEmpty(f.Tabla) ? null : f.Tabla, SqlDbType.NVarChar, 50),
                Parametro("@U", f.UsuarioId, SqlDbType.Int),
                Parametro("@D", f.Desde?.Date, SqlDbType.DateTime),
                Parametro("@H", f.Hasta?.Date.AddDays(1), SqlDbType.DateTime)
            };
            var pagina = new[]
            {
                Parametro("@Desde", (Math.Max(1, f.Pagina) - 1) * f.TamanioPagina), Parametro("@Cantidad", f.TamanioPagina)
            };
            return new ResultadoCambios
            {
                Total = Convert.ToInt32(EscribirEscalar("SELECT COUNT(*) FROM AuditoriaCambio a" + where, P())),
                Cambios = Lista(Leer(Select + where + " ORDER BY a.Id DESC OFFSET @Desde ROWS FETCH NEXT @Cantidad ROWS ONLY", P().Concat(pagina)))
            };
        }

        // Quienes hicieron algun cambio, para el filtro.
        public Dictionary<int, string> ListarUsuarios()
        {
            var t = Leer("SELECT Id, NombreUsuario FROM Usuario u WHERE EXISTS (SELECT 1 FROM AuditoriaCambio a WHERE a.UsuarioId = u.Id) ORDER BY NombreUsuario");
            return t.Rows.Cast<DataRow>().ToDictionary(r => (int)r["Id"], r => (string)r["NombreUsuario"]);
        }

        private static List<AuditoriaCambio> Lista(DataTable t) => t.Rows.Cast<DataRow>().Select(r => new AuditoriaCambio
        {
            Id = (int)r["Id"],
            Tabla = (string)r["Tabla"],
            RegistroId = (int)r["RegistroId"],
            Campo = (string)r["Campo"],
            ValorAnterior = r["ValorAnterior"] as string,
            ValorNuevo = r["ValorNuevo"] as string,
            UsuarioId = r["UsuarioId"] as int?,
            NombreUsuario = r["NombreUsuario"] as string,
            Fecha = (DateTime)r["Fecha"]
        }).ToList();
    }
}
