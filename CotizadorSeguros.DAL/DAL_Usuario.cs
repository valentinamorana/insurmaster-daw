using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Usuario : BaseDAL
    {
        private static readonly string Columnas = @"
            Id, NombreUsuario, " + ColumnaDescifrada("Email") + @", PasswordHash, Bloqueado, BloqueoManual, DebeCambiarClave, IntentosFallidos, UltimoAcceso,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        private readonly DAL_Patente _patenteDal = new DAL_Patente();

        // A-01 (script 018): la columna DebeCambiarClave. La app la agrega si falta, al
        // arrancar y despues de un restore, asi una base o un backup anterior al 018
        // sigue andando. Con 0 en todas las filas el DVH no cambia (ver
        // VerificadorIntegridad.CalcularDVH). Devuelve true si la agrego.
        public bool AsegurarColumnaCambioClave() => Convert.ToInt32(EscribirEscalar(@"
            IF COL_LENGTH('dbo.Usuario', 'DebeCambiarClave') IS NOT NULL BEGIN SELECT 0; RETURN; END;
            ALTER TABLE dbo.Usuario ADD DebeCambiarClave BIT NOT NULL CONSTRAINT DF_Usuario_DebeCambiarClave DEFAULT 0;
            SELECT 1;")) == 1;

        public Usuario ObtenerPorNombre(string nombreUsuario)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario WHERE NombreUsuario = @N";
            var tabla = Leer(sql, new[] { Parametro("@N", nombreUsuario) });
            if (tabla.Rows.Count == 0) return null;
            var u = Mapear(tabla.Rows[0]);
            CargarComponentes(new List<Usuario> { u });
            return u;
        }

        public Usuario ObtenerPorId(int id)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            if (tabla.Rows.Count == 0) return null;
            var u = Mapear(tabla.Rows[0]);
            CargarComponentes(new List<Usuario> { u });
            return u;
        }

        // cargarComponentes es opcional porque el verificador de integridad
        // recorre la tabla entera y no necesita el arbol de seguridad de cada
        // fila: pedirlo ahi seria traer todo Componente al pedo en cada login.
        public List<Usuario> Listar(bool incluirInactivos = false, bool cargarComponentes = false)
        {
            var sql = "SELECT " + Columnas + " FROM Usuario "
                    + (incluirInactivos ? "" : "WHERE Activo = 1 ") + "ORDER BY NombreUsuario";
            var tabla = Leer(sql);
            var lista = new List<Usuario>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            if (cargarComponentes) CargarComponentes(lista);
            return lista;
        }

        public int Alta(Usuario u)
        {
            var sql = @"
                INSERT INTO Usuario
                    (NombreUsuario, Email, PasswordHash, Bloqueado, DebeCambiarClave, IntentosFallidos, UltimoAcceso,
                     FechaCreacion, CreadoPor, Activo, DVH)
                OUTPUT INSERTED.Id
                VALUES (@N, " + Cifrar("@E") + @", @P, @B, @DCC, @IF, @UA, @FC, @CP, 1, @DVH)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@N", u.NombreUsuario),
                Parametro("@E", (object)u.Email ?? DBNull.Value),
                Parametro("@P", u.PasswordHash),
                Parametro("@B", u.Bloqueado),
                Parametro("@DCC", u.DebeCambiarClave),
                Parametro("@IF", u.IntentosFallidos),
                Parametro("@UA", (object)u.UltimoAcceso ?? DBNull.Value),
                Parametro("@FC", u.FechaCreacion),
                Parametro("@CP", (object)u.CreadoPor ?? DBNull.Value),
                Parametro("@DVH", (object)u.DVH ?? DBNull.Value)
            });
            u.Id = id;
            return id;
        }

        // incluirAcceso: escribe tambien Bloqueado, IntentosFallidos y UltimoAcceso.
        // Solo para quien los fija a proposito (desbloquear, reactivar). Sin el, una
        // edicion o cambio de contrasena escribia los valores leidos antes y podia
        // borrar un intento de login registrado en el medio (RegistrarIntento suma
        // sin el lock de integridad) o pisar un bloqueo recien aplicado.
        public void Actualizar(Usuario u, bool incluirAcceso = false)
        {
            var actualizaPwd = !string.IsNullOrEmpty(u.PasswordHash);
            var sql = @"
                UPDATE Usuario SET
                    Email = " + Cifrar("@E") + @",
                    " + (incluirAcceso ? "Bloqueado = @B, BloqueoManual = CASE WHEN @B = 0 THEN 0 ELSE BloqueoManual END, IntentosFallidos = @IF, UltimoAcceso = @UA," : "") + @"
                    " + (actualizaPwd ? "PasswordHash = @P," : "") + @"
                    DebeCambiarClave = @DCC,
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
                Parametro("@DCC", u.DebeCambiarClave),
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)u.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", u.Id)
            };
            if (actualizaPwd) ps.Add(Parametro("@P", u.PasswordHash));
            EscribirFila("Usuario", u.Id, sql, ps);
        }

        // Solo las marcas de acceso del login, que NO integran el DVH. No toca el DVH ni
        // FechaModificacion (el desbloqueo automatico cuenta desde la ultima
        // modificacion real, el bloqueo), asi que no necesita el lock de integridad.
        public void ActualizarAcceso(int id, int intentosFallidos, DateTime? ultimoAcceso)
        {
            Escribir("UPDATE Usuario SET IntentosFallidos = @IF, UltimoAcceso = @UA WHERE Id = @Id",
                new[]
                {
                    Parametro("@IF", intentosFallidos),
                    Parametro("@UA", (object)ultimoAcceso ?? DBNull.Value),
                    Parametro("@Id", id)
                });
        }

        // Reserva un intento de login: suma 1 a IntentosFallidos en el motor y
        // devuelve el valor nuevo, o null si la cuenta ya esta bloqueada. Antes el
        // contador se leia, se incrementaba en memoria y se escribia: N intentos en
        // paralelo leian el mismo valor, todos pasaban el control y se probaban N
        // contrasenas aunque el limite fuera 3. Con el incremento atomico cada
        // intento recibe un numero distinto y el que pasa el limite ni se evalua.
        public int? RegistrarIntento(int id)
        {
            var valor = EscribirEscalar(@"
                UPDATE Usuario SET IntentosFallidos = IntentosFallidos + 1
                OUTPUT inserted.IntentosFallidos
                WHERE Id = @Id AND Bloqueado = 0",
                new[] { Parametro("@Id", id) });
            return valor == null || valor == DBNull.Value ? (int?)null : Convert.ToInt32(valor);
        }

        // Bloquea / desbloquea solo esas columnas (Actualizar escribia la fila entera
        // con lo leido al empezar el login y podia pisar un cambio hecho en el
        // medio). Desbloquear tambien reinicia el contador. FechaModificacion marca
        // el momento del bloqueo (de ahi cuenta el desbloqueo automatico de las
        // cuentas de administracion). Bloqueado integra el DVH: el llamador sella la
        // fila en la misma transaccion. Devuelve false si ya estaba en ese estado.
        // minimoIntentos: al bloquear por intentos fallidos, solo si el contador sigue
        // en el limite. Un login correcto en paralelo (doble clic en "Ingresar") lo
        // vuelve a 0, y entonces el otro pedido no debe bloquear la cuenta.
        public bool CambiarBloqueo(int id, bool bloqueado, int? minimoIntentos = null)
        {
            return EscribirFila("Usuario", id, @"
                UPDATE Usuario SET Bloqueado = @B,
                       BloqueoManual = CASE WHEN @B = 1 THEN BloqueoManual ELSE 0 END,
                       IntentosFallidos = CASE WHEN @B = 1 THEN IntentosFallidos ELSE 0 END,
                       FechaModificacion = @FM
                WHERE Id = @Id AND Bloqueado <> @B
                  AND (@Min IS NULL OR IntentosFallidos >= @Min)",
                new[]
                {
                    Parametro("@B", bloqueado),
                    Parametro("@FM", DateTime.Now),
                    Parametro("@Min", (object)minimoIntentos ?? DBNull.Value),
                    Parametro("@Id", id)
                }) > 0;
        }

        // Bloqueo / desbloqueo manual del webmaster. Bloquear marca la cuenta como
        // bloqueada a mano (tambien una que ya estaba bloqueada por intentos: pasa a
        // ser manual y deja de vencer sola). Desbloquear levanta cualquier bloqueo y
        // reinicia el contador. Mismo contrato que CambiarBloqueo: Bloqueado y
        // BloqueoManual integran el DVH y el llamador sella la fila en la misma
        // transaccion. Devuelve false si no habia nada que cambiar.
        public bool CambiarBloqueoManual(int id, bool bloquear, int? actor)
        {
            var sql = bloquear
                ? @"UPDATE Usuario SET Bloqueado = 1, BloqueoManual = 1,
                           FechaModificacion = @FM, ModificadoPor = @MP
                    WHERE Id = @Id AND Activo = 1 AND BloqueoManual = 0"
                : @"UPDATE Usuario SET Bloqueado = 0, BloqueoManual = 0, IntentosFallidos = 0,
                           FechaModificacion = @FM, ModificadoPor = @MP
                    WHERE Id = @Id AND Bloqueado = 1";
            return EscribirFila("Usuario", id, sql, new[]
            {
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)actor ?? DBNull.Value),
                Parametro("@Id", id)
            }) > 0;
        }

        // Reemplaza el hash de la contrasena (re-hash del formato legado en el login)
        // solo si sigue siendo el que se verifico: si la contrasena se cambio en el
        // medio, no se pisa. El llamador sella la fila (PasswordHash integra el DVH).
        public bool ActualizarPasswordHash(int id, string hashAnterior, string hashNuevo)
        {
            return Escribir("UPDATE Usuario SET PasswordHash = @Nuevo WHERE Id = @Id AND PasswordHash = @Anterior",
                new[]
                {
                    Parametro("@Nuevo", hashNuevo),
                    Parametro("@Anterior", hashAnterior),
                    Parametro("@Id", id)
                }) > 0;
        }

        // Vuelve a habilitar un usuario dado de baja. El resto de la fila (y su
        // DVH) lo escribe Actualizar en la misma unidad de trabajo.
        public void Reactivar(int id)
        {
            EscribirFila("Usuario", id, "UPDATE Usuario SET Activo = 1 WHERE Id = @Id", new[] { Parametro("@Id", id) });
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

        public void Baja(int id, int? usuario, string dvh)
        {
            EscribirFila("Usuario", id, @"UPDATE Usuario SET Activo = 0, DVH = @DVH,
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

        // ---- Asignacion de componentes (UsuarioComponente) ----

        public List<UsuarioComponente> ListarVinculosComponente()
        {
            var tabla = Leer(@"SELECT UsuarioId, ComponenteId, ISNULL(DVH, '') AS DVH
                               FROM UsuarioComponente ORDER BY UsuarioId, ComponenteId");
            var lista = new List<UsuarioComponente>();
            foreach (DataRow r in tabla.Rows)
                lista.Add(new UsuarioComponente
                {
                    UsuarioId = Convert.ToInt32(r["UsuarioId"]),
                    ComponenteId = Convert.ToInt32(r["ComponenteId"]),
                    DVH = r["DVH"].ToString()
                });
            return lista;
        }

        public void AsignarComponente(int usuarioId, int componenteId, string dvh)
        {
            var sql = @"IF NOT EXISTS (SELECT 1 FROM UsuarioComponente WHERE UsuarioId=@U AND ComponenteId=@C)
                            INSERT INTO UsuarioComponente (UsuarioId, ComponenteId, DVH) VALUES (@U, @C, @DVH)
                        ELSE
                            UPDATE UsuarioComponente SET DVH = @DVH WHERE UsuarioId=@U AND ComponenteId=@C";
            Escribir(sql, new[]
            {
                Parametro("@U", usuarioId),
                Parametro("@C", componenteId),
                Parametro("@DVH", (object)dvh ?? DBNull.Value)
            });
        }

        public void ActualizarDVHVinculo(int usuarioId, int componenteId, string dvh)
        {
            Escribir("UPDATE UsuarioComponente SET DVH = @DVH WHERE UsuarioId = @U AND ComponenteId = @C",
                new[]
                {
                    Parametro("@DVH", (object)dvh ?? DBNull.Value),
                    Parametro("@U", usuarioId),
                    Parametro("@C", componenteId)
                });
        }

        public void QuitarComponente(int usuarioId, int componenteId)
        {
            Escribir("DELETE FROM UsuarioComponente WHERE UsuarioId = @U AND ComponenteId = @C",
                new[] { Parametro("@U", usuarioId), Parametro("@C", componenteId) });
        }

        public void QuitarTodosLosComponentes(int usuarioId)
        {
            Escribir("DELETE FROM UsuarioComponente WHERE UsuarioId = @U",
                new[] { Parametro("@U", usuarioId) });
        }

        // ---- Carga del arbol de seguridad ----

        // Resuelve los componentes de varios usuarios con dos consultas fijas en
        // vez de dos por usuario, y comparte las instancias del arbol entre
        // todos: es el mismo grafo, no una copia por fila.
        private void CargarComponentes(List<Usuario> usuarios)
        {
            if (usuarios.Count == 0) return;

            var porId = _patenteDal.ListarTodos().ToDictionary(c => c.Id);
            var usuariosPorId = usuarios.ToDictionary(u => u.Id);

            foreach (var vinculo in ListarVinculosComponente())
            {
                if (!usuariosPorId.TryGetValue(vinculo.UsuarioId, out var usuario)) continue;
                if (!porId.TryGetValue(vinculo.ComponenteId, out var componente)) continue;
                usuario.Componentes.Add(componente);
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
                BloqueoManual = Convert.ToBoolean(r["BloqueoManual"]),
                DebeCambiarClave = Convert.ToBoolean(r["DebeCambiarClave"]),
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
