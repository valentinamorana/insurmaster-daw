using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Acceso al arbol de seguridad: la tabla Componente guarda patentes y
    // familias con un discriminador, y FamiliaHijo guarda las aristas.
    public class DAL_Patente : BaseDAL
    {
        private const string Cols = @"
            Id, Nombre, TipoComponente, Codigo, EsSistema,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        // ---- Lectura ----

        // Punto unico de armado del arbol: trae todos los componentes y les
        // engancha los hijos. El resto de los Listar filtran sobre esto para
        // que una familia siempre venga con su composicion cargada.
        public List<Componente> ListarTodos(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Cols + " FROM Componente "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ")
                    + "ORDER BY TipoComponente, Nombre";
            var tabla = Leer(sql);

            var componentes = new List<Componente>();
            foreach (DataRow r in tabla.Rows) componentes.Add(Mapear(r));

            EngancharHijos(componentes);
            return componentes;
        }

        public List<Patente> ListarPatentes(bool incluirInactivos = false)
        {
            return ListarTodos(incluirInactivos).OfType<Patente>()
                   .OrderBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public List<Familia> ListarFamilias(bool incluirInactivos = false)
        {
            return ListarTodos(incluirInactivos).OfType<Familia>()
                   .OrderBy(f => f.Nombre, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public Componente ObtenerComponente(int id, bool incluirInactivos = true)
        {
            return ListarTodos(incluirInactivos).FirstOrDefault(c => c.Id == id);
        }

        public Componente ObtenerPorCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;
            return ListarTodos(incluirInactivos: true)
                   .FirstOrDefault(c => string.Equals(c.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
        }

        // Une cada familia con sus hijos resolviendo las aristas contra la
        // misma lista, de modo que una familia dentro de otra queda apuntando
        // a la MISMA instancia y el recorrido recursivo funciona a cualquier
        // profundidad.
        private void EngancharHijos(List<Componente> componentes)
        {
            var porId = componentes.ToDictionary(c => c.Id);
            foreach (var vinculo in ListarVinculosFamilia())
            {
                if (!porId.TryGetValue(vinculo.FamiliaId, out var padre)) continue;
                if (!porId.TryGetValue(vinculo.HijoId, out var hijo)) continue;
                (padre as Familia)?.AgregarHijo(hijo);
            }
        }

        // ---- Alta / modificacion / baja ----

        public int AltaPatente(Patente p)
        {
            return Alta(p.Nombre, Componente.TipoPatente, p.Codigo, p.EsSistema, p.FechaCreacion, p.CreadoPor, p.DVH,
                        id => p.Id = id);
        }

        public int AltaFamilia(Familia f)
        {
            return Alta(f.Nombre, Componente.TipoFamilia, null, f.EsSistema, f.FechaCreacion, f.CreadoPor, f.DVH,
                        id => f.Id = id);
        }

        private int Alta(string nombre, string tipo, string codigo, bool esSistema,
                         DateTime fechaCreacion, int? creadoPor, string dvh, Action<int> asignarId)
        {
            var sql = @"
                INSERT INTO Componente (Nombre, TipoComponente, Codigo, EsSistema, FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (@N, @T, @C, @ES, @FC, @CP, 1, @DVH)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@N", nombre),
                Parametro("@T", tipo),
                Parametro("@C", (object)codigo ?? DBNull.Value),
                Parametro("@ES", esSistema),
                Parametro("@FC", fechaCreacion),
                Parametro("@CP", (object)creadoPor ?? DBNull.Value),
                Parametro("@DVH", (object)dvh ?? DBNull.Value)
            });
            asignarId(id);
            return id;
        }

        public void Actualizar(Componente c)
        {
            var sql = @"
                UPDATE Componente SET
                    Nombre = @N, Codigo = @C, Activo = @A, DVH = @DVH,
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            Escribir(sql, new[]
            {
                Parametro("@N", c.Nombre),
                Parametro("@C", (object)c.Codigo ?? DBNull.Value),
                Parametro("@A", c.Activo),
                Parametro("@DVH", (object)c.DVH ?? DBNull.Value),
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)c.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", c.Id)
            });
        }

        public void Baja(int id, int? usuario, string dvh)
        {
            Escribir(@"UPDATE Componente SET Activo = 0, DVH = @DVH,
                              FechaModificacion = @FM, ModificadoPor = @MP
                       WHERE Id = @Id",
                new[]
                {
                    Parametro("@Id", id),
                    Parametro("@DVH", (object)dvh ?? DBNull.Value),
                    Parametro("@FM", DateTime.Now),
                    Parametro("@MP", (object)usuario ?? DBNull.Value)
                });
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Componente SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        public List<string> ListarDVH()
        {
            var tabla = Leer("SELECT ISNULL(DVH, '') AS DVH FROM Componente ORDER BY Id");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        // ---- Aristas del arbol (FamiliaHijo) ----

        public List<FamiliaHijo> ListarVinculosFamilia()
        {
            var tabla = Leer(@"SELECT FamiliaId, HijoId, ISNULL(DVH, '') AS DVH
                               FROM FamiliaHijo ORDER BY FamiliaId, HijoId");
            var lista = new List<FamiliaHijo>();
            foreach (DataRow r in tabla.Rows)
                lista.Add(new FamiliaHijo
                {
                    FamiliaId = Convert.ToInt32(r["FamiliaId"]),
                    HijoId = Convert.ToInt32(r["HijoId"]),
                    DVH = r["DVH"].ToString()
                });
            return lista;
        }

        public void AgregarHijoAFamilia(int familiaId, int hijoId, string dvh)
        {
            var sql = @"IF NOT EXISTS (SELECT 1 FROM FamiliaHijo WHERE FamiliaId=@F AND HijoId=@H)
                            INSERT INTO FamiliaHijo (FamiliaId, HijoId, DVH) VALUES (@F, @H, @DVH)
                        ELSE
                            UPDATE FamiliaHijo SET DVH = @DVH WHERE FamiliaId=@F AND HijoId=@H";
            Escribir(sql, new[]
            {
                Parametro("@F", familiaId),
                Parametro("@H", hijoId),
                Parametro("@DVH", (object)dvh ?? DBNull.Value)
            });
        }

        public void ActualizarDVHVinculo(int familiaId, int hijoId, string dvh)
        {
            Escribir("UPDATE FamiliaHijo SET DVH = @DVH WHERE FamiliaId = @F AND HijoId = @H",
                new[]
                {
                    Parametro("@DVH", (object)dvh ?? DBNull.Value),
                    Parametro("@F", familiaId),
                    Parametro("@H", hijoId)
                });
        }

        public void QuitarHijoDeFamilia(int familiaId, int hijoId)
        {
            Escribir("DELETE FROM FamiliaHijo WHERE FamiliaId = @F AND HijoId = @H",
                new[] { Parametro("@F", familiaId), Parametro("@H", hijoId) });
        }

        public void VaciarFamilia(int familiaId)
        {
            Escribir("DELETE FROM FamiliaHijo WHERE FamiliaId = @F",
                new[] { Parametro("@F", familiaId) });
        }


        // ---- Consultas de uso (para no dejar huerfanos al dar de baja) ----

        public List<string> FamiliasQueContienen(int componenteId)
        {
            var tabla = Leer(@"SELECT c.Nombre
                               FROM FamiliaHijo fh
                               JOIN Componente c ON c.Id = fh.FamiliaId
                               WHERE fh.HijoId = @H
                               ORDER BY c.Nombre",
                new[] { Parametro("@H", componenteId) });
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["Nombre"].ToString());
            return lista;
        }

        public List<string> UsuariosConComponente(int componenteId)
        {
            var tabla = Leer(@"SELECT u.NombreUsuario
                               FROM UsuarioComponente uc
                               JOIN Usuario u ON u.Id = uc.UsuarioId
                               WHERE uc.ComponenteId = @C AND u.Activo = 1
                               ORDER BY u.NombreUsuario",
                new[] { Parametro("@C", componenteId) });
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["NombreUsuario"].ToString());
            return lista;
        }

        // ---- Mapeo ----

        private static Componente Mapear(DataRow r)
        {
            var tipo = r["TipoComponente"].ToString();
            Componente c;

            if (tipo == Componente.TipoFamilia)
            {
                c = new Familia { Nombre = r["Nombre"].ToString() };
            }
            else
            {
                var p = new Patente { Nombre = r["Nombre"].ToString() };
                if (r["Codigo"] != DBNull.Value) p.SetCodigo(r["Codigo"].ToString());
                c = p;
            }

            c.Id = Convert.ToInt32(r["Id"]);
            c.EsSistema = Convert.ToBoolean(r["EsSistema"]);
            c.FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]);
            c.FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]);
            c.CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]);
            c.ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]);
            c.Activo = Convert.ToBoolean(r["Activo"]);
            c.DVH = r["DVH"] == DBNull.Value ? null : r["DVH"].ToString();
            return c;
        }
    }
}
