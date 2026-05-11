using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Permiso : BaseDAL
    {
        private const string Cols = @"
            Id, Nombre, TipoComponente, Codigo,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo";

        public List<Permiso> ListarPermisos(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Componente WHERE TipoComponente = 'Permiso' "
                    + (incluirInactivos ? "" : "AND Activo = 1 ") + "ORDER BY Nombre";
            var tabla = Leer(sql);
            var lista = new List<Permiso>();
            foreach (DataRow r in tabla.Rows) lista.Add(MapearPermiso(r));
            return lista;
        }

        public List<Familia> ListarFamilias(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Componente WHERE TipoComponente = 'Familia' "
                    + (incluirInactivos ? "" : "AND Activo = 1 ") + "ORDER BY Nombre";
            var tabla = Leer(sql);
            var familias = new List<Familia>();
            foreach (DataRow r in tabla.Rows) familias.Add(MapearFamilia(r));

            if (familias.Count == 0) return familias;

            var todos = ListarTodos();
            var hijos = LeerHijos();
            foreach (var f in familias)
            {
                var ids = hijos.Where(h => h.familiaId == f.Id).Select(h => h.hijoId).ToList();
                f.Hijos = todos.Where(c => ids.Contains(c.Id)).ToList();
            }
            return familias;
        }

        public List<Componente> ListarTodos(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Componente "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY TipoComponente, Nombre";
            var tabla = Leer(sql);
            var lista = new List<Componente>();
            foreach (DataRow r in tabla.Rows) lista.Add(MapearComponente(r));

            // Cargar hijos de las familias
            var hijos = LeerHijos();
            foreach (var f in lista.OfType<Familia>())
            {
                var ids = hijos.Where(h => h.familiaId == f.Id).Select(h => h.hijoId).ToList();
                f.Hijos = lista.Where(c => ids.Contains(c.Id)).ToList();
            }
            return lista;
        }

        public Componente ObtenerComponente(int id)
        {
            var sql = "SELECT " + Cols + " FROM Componente WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : MapearComponente(tabla.Rows[0]);
        }

        public int AltaPermiso(Permiso p)
        {
            var sql = @"
                INSERT INTO Componente (Nombre, TipoComponente, Codigo, FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@N, 'Permiso', @C, @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@N", p.Nombre),
                Parametro("@C", (object)p.Codigo ?? DBNull.Value),
                Parametro("@FC", p.FechaCreacion),
                Parametro("@CP", (object)p.CreadoPor ?? DBNull.Value)
            });
            p.Id = id;
            return id;
        }

        public int AltaFamilia(Familia f)
        {
            var sql = @"
                INSERT INTO Componente (Nombre, TipoComponente, Codigo, FechaCreacion, CreadoPor, Activo)
                OUTPUT INSERTED.Id
                VALUES (@N, 'Familia', NULL, @FC, @CP, 1)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@N", f.Nombre),
                Parametro("@FC", f.FechaCreacion),
                Parametro("@CP", (object)f.CreadoPor ?? DBNull.Value)
            });
            f.Id = id;
            return id;
        }

        public void AgregarHijoAFamilia(int familiaId, int hijoId)
        {
            var sql = @"IF NOT EXISTS (SELECT 1 FROM FamiliaHijo WHERE FamiliaId=@F AND HijoId=@H)
                        INSERT INTO FamiliaHijo (FamiliaId, HijoId) VALUES (@F, @H)";
            Escribir(sql, new[] { Parametro("@F", familiaId), Parametro("@H", hijoId) });
        }

        public void QuitarHijoDeFamilia(int familiaId, int hijoId)
        {
            Escribir("DELETE FROM FamiliaHijo WHERE FamiliaId = @F AND HijoId = @H",
                new[] { Parametro("@F", familiaId), Parametro("@H", hijoId) });
        }

        private List<(int familiaId, int hijoId)> LeerHijos()
        {
            var tabla = Leer("SELECT FamiliaId, HijoId FROM FamiliaHijo");
            var res = new List<(int, int)>();
            foreach (DataRow r in tabla.Rows)
                res.Add((Convert.ToInt32(r["FamiliaId"]), Convert.ToInt32(r["HijoId"])));
            return res;
        }

        private static Componente MapearComponente(DataRow r)
        {
            var tipo = r["TipoComponente"].ToString();
            return tipo == "Familia" ? (Componente)MapearFamilia(r) : MapearPermiso(r);
        }

        private static Permiso MapearPermiso(DataRow r)
        {
            var p = new Permiso { Id = Convert.ToInt32(r["Id"]), Nombre = r["Nombre"].ToString(), TipoComponente = "Permiso" };
            if (r["Codigo"] != DBNull.Value) p.SetCodigo(r["Codigo"].ToString());
            CompletarAuditoria(p, r);
            return p;
        }

        private static Familia MapearFamilia(DataRow r)
        {
            var f = new Familia { Id = Convert.ToInt32(r["Id"]), Nombre = r["Nombre"].ToString(), TipoComponente = "Familia" };
            CompletarAuditoria(f, r);
            return f;
        }

        private static void CompletarAuditoria(Componente c, DataRow r)
        {
            c.FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]);
            c.FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]);
            c.CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]);
            c.ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]);
            c.Activo = Convert.ToBoolean(r["Activo"]);
        }
    }
}
