using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Reglas del arbol de seguridad Usuario - Familia - Patente.
    public class BO_Patente
    {
        // Auditoria A-04: la pagina ya controla la patente; la BO la repite.
        // Patentes.aspx (nombre de una patente) y Familias.aspx (familias).
        public const string PatenteAbmPatente = CodigoPatente.AbmPatente;
        public const string PatenteAbmFamilia = CodigoPatente.AbmFamilia;

        private readonly DAL_Patente _dal = new DAL_Patente();

        // ---- Consultas ----

        public List<Patente> ListarPatentes(bool incluirInactivos = false) => _dal.ListarPatentes(incluirInactivos);
        public List<Familia> ListarFamilias(bool incluirInactivos = false) => _dal.ListarFamilias(incluirInactivos);
        public List<Componente> ListarTodos(bool incluirInactivos = false) => _dal.ListarTodos(incluirInactivos);
        public Componente ObtenerComponente(int id) => _dal.ObtenerComponente(id);

        public List<string> FamiliasQueContienen(int componenteId) => _dal.FamiliasQueContienen(componenteId);
        public List<string> UsuariosConComponente(int componenteId) => _dal.UsuariosConComponente(componenteId);

        // ---- Patentes ----

        // No hay alta de patentes: cada una la define el sistema junto con el codigo
        // que la consulta (ver Patentes.aspx.cs). Desde la aplicacion solo se cambia
        // su nombre descriptivo; el codigo queda fijo porque lo usan las paginas.
        public void ActualizarNombrePatente(int id, string nombre)
        {
            BO_Usuario.ExigirPatente(PatenteAbmPatente);
            nombre = (nombre ?? "").Trim();
            ValidarNombre(nombre);
            var patente = _dal.ObtenerComponente(id) as Patente;
            if (patente == null) throw new ExcepcionNegocio(Textos.T("ERR_PATENTE_NO_EXISTE"));

            var nombreAnterior = patente.Nombre;
            patente.Nombre = nombre;
            Auditoria.AsignarModificacion(patente);
            patente.DVH = VerificadorIntegridad.CalcularDVH(patente);
            using (var uow = new UnidadDeTrabajo())
            {
                // Locks de integridad antes de escribir (ver VerificadorIntegridad.EscribirProtegido).
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaComponente, VerificadorIntegridad.TablaFamiliaHijo);
                _dal.Actualizar(patente);
                VerificadorIntegridad.RecalcularDVVComponente();
                uow.Confirmar();
            }
            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Patente",
                $"Modificación Patente #{id} {patente.Codigo}: nombre '{nombreAnterior}' -> '{nombre}'");
        }

        // ---- Familias ----

        public int CrearFamilia(string nombre)
        {
            BO_Usuario.ExigirPatente(PatenteAbmFamilia);
            nombre = (nombre ?? "").Trim();
            ValidarNombre(nombre);
            // Solo entre las activas: una familia dada de baja no se ve en la pantalla ni
            // se puede recuperar, y su nombre quedaba bloqueado para siempre.
            if (_dal.ListarFamilias()
                    .Exists(f => string.Equals(f.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_NOMBRE_EXISTE", nombre));

            var familia = new Familia(nombre);
            Auditoria.AsignarCreacion(familia);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaComponente, VerificadorIntegridad.TablaFamiliaHijo);
                var id = _dal.AltaFamilia(familia);
                familia.Id = id;
                _dal.ActualizarDVH(id, VerificadorIntegridad.CalcularDVH(familia));
                VerificadorIntegridad.RecalcularDVVComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Familia",
                $"Alta Familia #{familia.Id} {nombre}");
            return familia.Id;
        }

        // Nombre y composicion se guardan juntos porque la pantalla los edita
        // juntos. Separado en dos operaciones, un rechazo de la composicion (un
        // ciclo, por ejemplo) dejaba el nombre ya cambiado y el arbol viejo.
        public void GuardarFamilia(int id, string nombre, IEnumerable<int> hijosIds)
        {
            BO_Usuario.ExigirPatente(PatenteAbmFamilia);
            nombre = (nombre ?? "").Trim();
            ValidarNombre(nombre);

            var arbol = _dal.ListarTodos(incluirInactivos: true);
            var familia = arbol.OfType<Familia>().FirstOrDefault(f => f.Id == id);
            if (familia == null) throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_NO_EXISTE"));

            if (arbol.OfType<Familia>().Any(f => f.Id != id && f.Activo &&
                    string.Equals(f.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_NOMBRE_OTRA", nombre));

            // Todas las validaciones del arbol resueltas antes de escribir nada.
            var deseados = (hijosIds ?? Enumerable.Empty<int>()).Distinct().ToList();
            foreach (var hijoId in deseados)
            {
                var hijo = arbol.FirstOrDefault(c => c.Id == hijoId);
                if (hijo == null)
                    throw new ExcepcionNegocio(Textos.T("ERR_COMPONENTE_NO_DISPONIBLE"));
                ValidarVinculo(familia, hijo);
            }

            var actuales = familia.Hijos.Select(h => h.Id).ToList();
            var agregados = deseados.Except(actuales).ToList();
            var quitados = actuales.Except(deseados).ToList();

            // Una familia que tiene (o pasaria a tener) WEBMASTER solo la edita un webmaster.
            var tocaWebmaster = familia.TienePatente(BO_Usuario.PatenteWebmaster)
                || agregados.Any(h => arbol.First(c => c.Id == h).TienePatente(BO_Usuario.PatenteWebmaster));
            if (tocaWebmaster && !BO_Usuario.ActorEsWebmaster())
                throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_SOLO_WEBMASTER"));
            var cambiaNombre = !string.Equals(familia.Nombre, nombre, StringComparison.Ordinal);
            var cambiaArbol = agregados.Count > 0 || quitados.Count > 0;

            // Las familias de fabrica (Administrador, Webmaster...) sostienen el acceso
            // al propio ABM: se les puede agregar, pero no renombrarlas ni sacarles nada.
            if (familia.EsSistema && (cambiaNombre || quitados.Count > 0))
                throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_SISTEMA"));
            if (!cambiaNombre && !cambiaArbol) return;

            var nombreAnterior = familia.Nombre;
            familia.Nombre = nombre;
            Auditoria.AsignarModificacion(familia);
            familia.DVH = VerificadorIntegridad.CalcularDVH(familia);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaComponente, VerificadorIntegridad.TablaFamiliaHijo);
                if (cambiaNombre)
                {
                    _dal.Actualizar(familia);
                    VerificadorIntegridad.RecalcularDVVComponente();
                }

                foreach (var hijoId in quitados) _dal.QuitarHijoDeFamilia(id, hijoId);
                foreach (var hijoId in agregados)
                {
                    var vinculo = new FamiliaHijo { FamiliaId = id, HijoId = hijoId };
                    _dal.AgregarHijoAFamilia(id, hijoId, VerificadorIntegridad.CalcularDVH(vinculo));
                }
                if (cambiaArbol) VerificadorIntegridad.RecalcularDVVFamiliaHijo();

                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Familia",
                $"Modificación Familia #{id} " +
                (cambiaNombre ? $"({nombreAnterior} -> {nombre})" : $"({nombre})") +
                $": +{agregados.Count} / -{quitados.Count} componentes");
        }

        // ---- Baja ----

        public void Baja(int id)
        {
            var componente = _dal.ObtenerComponente(id);
            if (componente == null) throw new ExcepcionNegocio(Textos.T("ERR_COMPONENTE_NO_EXISTE"));
            // Una familia se da de baja desde Familias.aspx y una patente desde Patentes.aspx.
            BO_Usuario.ExigirPatente(componente.EsFamilia ? PatenteAbmFamilia : PatenteAbmPatente);
            if (componente.EsSistema)
                throw new ExcepcionNegocio(Textos.T("ERR_COMPONENTE_SISTEMA_BAJA"));

            var familias = _dal.FamiliasQueContienen(id);
            if (familias.Count > 0)
                throw new ExcepcionNegocio(
                    Textos.T("ERR_COMPONENTE_EN_FAMILIAS", string.Join(", ", familias)));

            var usuarios = _dal.UsuariosConComponente(id);
            if (usuarios.Count > 0)
                throw new ExcepcionNegocio(
                    Textos.T("ERR_COMPONENTE_EN_USUARIOS", string.Join(", ", usuarios)));

            componente.Activo = false;
            Auditoria.AsignarModificacion(componente);
            var dvh = VerificadorIntegridad.CalcularDVH(componente);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaComponente, VerificadorIntegridad.TablaFamiliaHijo);
                // Una familia que se da de baja se vacia: sus aristas dejarian
                // vinculos colgando de un nodo que ya no participa del arbol.
                if (componente.EsFamilia) _dal.VaciarFamilia(id);
                _dal.Baja(id, Auditoria.UsuarioActual(), dvh);
                VerificadorIntegridad.RecalcularDVVComponente();
                VerificadorIntegridad.RecalcularDVVFamiliaHijo();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, componente.EsFamilia ? "Familia" : "Patente",
                $"Baja {componente.TipoComponente} #{id} {componente.Nombre}");
        }

        // ---- Validaciones ----

        // El chequeo que hace que el composite no se convierta en un grafo
        // ciclico: si el hijo ya contiene (a cualquier profundidad) a la familia
        // que lo va a adoptar, se arma un ciclo y cualquier recorrido del arbol
        // pasa a ser infinito.
        private static void ValidarVinculo(Familia familia, Componente hijo)
        {
            if (hijo.Id == familia.Id)
                throw new ExcepcionNegocio(Textos.T("ERR_FAMILIA_SE_CONTIENE"));

            if (hijo.ContieneA(familia.Id))
                throw new ExcepcionNegocio(
                    Textos.T("ERR_FAMILIA_CICLO", hijo.Nombre, familia.Nombre));

            if (!hijo.Activo)
                throw new ExcepcionNegocio(Textos.T("ERR_COMPONENTE_DADO_DE_BAJA", hijo.Nombre));
        }

        private static void ValidarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ExcepcionNegocio(Textos.T("ERR_PATENTE_NOMBRE_REQUERIDO"));
            if (nombre.Length < 3 || nombre.Length > 100)
                throw new ExcepcionNegocio(Textos.T("ERR_PATENTE_NOMBRE_LARGO"));
            ValidacionTexto.ExigirNombre(nombre, "CAMPO_NOMBRE", 3, 100);
        }
    }
}
