using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Usuario : BaseDAL
    {
        private const string Columnas = @"
            Id, NombreUsuario, Email, PasswordHash, Bloqueado, IntentosFallidos, UltimoAcceso,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        private readonly DAL_Permiso _permisoDal = new DAL_Permiso();

        public Usuario ObtenerPorNombre(string nombreUsuario)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario WHERE NombreUsuario = @N";
            var tabla = Leer(sql, new[] { Parametro("@N", nombreUsuario) });
            if (tabla.Rows.Count == 0) return null;
            var u = Mapear(tabla.Rows[0]);
            CargarPermisos(u);
            return u;
        }

        public Usuario ObtenerPorId(int id)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            if (tabla.Rows.Count == 0) return null;
            var u = Mapear(tabla.Rows[0]);
            CargarPermisos(u);
            return u;
        }

        public List<Usuario> Listar(bool incluirInactivos = false)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY NombreUsuario";
            var tabla = Leer(sql);
            var lista = new List<Usuario>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public int Alta(Usuario u)
        {
            var sql = @"
                INSERT INTO Usuario
                    (NombreUsuario, Email, PasswordHash, Bloqueado, IntentosFallidos, UltimoAcceso,
                     FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (@N, @E, @P, @B, @IF, @UA, @FC, @CP, 1, @DVH)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@N", u.NombreUsuario),
                Parametro("@E", (object)u.Email ?? DBNull.Value),
                Parametro("@P", u.PasswordHash),
                Parametro("@B", u.Bloqueado),
                Parametro("@IF", u.IntentosFallidos),
                Parametro("@UA", (object)u.UltimoAcceso ?? DBNull.Value),
                Parametro("@FC", u.FechaCreacion),
                Parametro("@CP", (object)u.CreadoPor ?? DBNull.Value),
                Parametro("@DVH", (object)u.DVH ?? DBNull.Value)
            });
            u.Id = id;
            return id;
        }

        public void Actualizar(Usuario u)
        {
            var actualizaPwd = !string.IsNullOrEmpty(u.PasswordHash);
            var sql = @"
                UPDATE Usuario SET
                    Email = @E, Bloqueado = @B, IntentosFallidos = @IF, UltimoAcceso = @UA,
                    " + (actualizaPwd ? "PasswordHash = @P," : "") + @"
                    DVH = @DVH,
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            var ps = new List<System.Data.SqlClient.SqlParameter>
            {
                Parametro("@E", (object)u.Email ?? DBNull.Value),
                Parametro("@B", u.Bloqueado),
                Parametro("@IF", u.IntentosFallidos),
                Parametro("@UA", (object)u.UltimoAcceso ?? DBNull.Value),
                Parametro("@DVH", (object)u.DVH ?? DBNull.Value),
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)u.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", u.Id)
            };
            if (actualizaPwd) ps.Add(Parametro("@P", u.PasswordHash));
            Escribir(sql, ps);
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Usuario SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        public List<string> ListarDVH(bool incluirInactivos = true)
        {
            var sql = "SELECT ISNULL(DVH, '') AS DVH FROM Usuario "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY Id";
            var tabla = Leer(sql);
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        public bool Existe(string nombreUsuario)
        {
            var c = (int)EscribirEscalar("SELECT COUNT(1) FROM Usuario WHERE NombreUsuario = @N",
                new[] { Parametro("@N", nombreUsuario) });
            return c > 0;
        }

        public void AsignarComponente(int usuarioId, int componenteId)
        {
            var sql = @"IF NOT EXISTS (SELECT 1 FROM UsuarioComponente WHERE UsuarioId=@U AND ComponenteId=@C)
                        INSERT INTO UsuarioComponente (UsuarioId, ComponenteId) VALUES (@U, @C)";
            Escribir(sql, new[] { Parametro("@U", usuarioId), Parametro("@C", componenteId) });
        }

        public void QuitarComponente(int usuarioId, int componenteId)
        {
            Escribir("DELETE FROM UsuarioComponente WHERE UsuarioId = @U AND ComponenteId = @C",
                new[] { Parametro("@U", usuarioId), Parametro("@C", componenteId) });
        }

        public void Baja(int id, int? usuario, string dvh)
        {
            Escribir(@"UPDATE Usuario SET Activo = 0, DVH = @DVH,
                              FechaModificacion = @F, ModificadoPor = @U
                       WHERE Id = @Id",
                new[]
                {
                    Parametro("@Id", id),
                    Parametro("@DVH", (object)dvh ?? DBNull.Value),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value)
                });
        }

        private void CargarPermisos(Usuario u)
        {
            var sql = @"SELECT ComponenteId FROM UsuarioComponente WHERE UsuarioId = @U";
            var tabla = Leer(sql, new[] { Parametro("@U", u.Id) });
            if (tabla.Rows.Count == 0) return;

            var todosLosComponentes = _permisoDal.ListarTodos();
            foreach (DataRow r in tabla.Rows)
            {
                var compId = Convert.ToInt32(r["ComponenteId"]);
                var c = todosLosComponentes.FirstOrDefault(x => x.Id == compId);
                if (c != null) u.Permisos.Add(c);
            }
        }

        internal static Usuario Mapear(DataRow r)
        {
            return new Usuario
            {
                Id = Convert.ToInt32(r["Id"]),
                NombreUsuario = r["NombreUsuario"].ToString(),
                Email = r["Email"] == DBNull.Value ? null : r["Email"].ToString(),
                PasswordHash = r["PasswordHash"].ToString(),
                Bloqueado = Convert.ToBoolean(r["Bloqueado"]),
                IntentosFallidos = Convert.ToInt32(r["IntentosFallidos"]),
                UltimoAcceso = r["UltimoAcceso"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["UltimoAcceso"]),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]),
                Activo = Convert.ToBoolean(r["Activo"]),
                DVH = r["DVH"] == DBNull.Value ? null : r["DVH"].ToString()
            };
        }
    }
}
