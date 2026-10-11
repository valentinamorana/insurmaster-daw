using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Reglas del arbol de seguridad Usuario - Familia - Patente.
    public class BO_Patente
    {
        // El codigo es lo que las paginas escriben en PatentesRequeridas, asi
        // que se acota a un identificador: mayusculas, digitos y guion bajo.
        private static readonly Regex FormatoCodigo = new Regex("^[A-Z][A-Z0-9_]{2,49}$");

        private readonly DAL_Patente _dal = new DAL_Patente();

        // ---- Consultas ----

        public List<Patente> ListarPatentes(bool incluirInactivos = false) => _dal.ListarPatentes(incluirInactivos);
        public List<Familia> ListarFamilias(bool incluirInactivos = false) => _dal.ListarFamilias(incluirInactivos);
        public List<Componente> ListarTodos(bool incluirInactivos = false) => _dal.ListarTodos(incluirInactivos);
        public Componente ObtenerComponente(int id) => _dal.ObtenerComponente(id);

        public List<string> FamiliasQueContienen(int componenteId) => _dal.FamiliasQueContienen(componenteId);
        public List<string> UsuariosConComponente(int componenteId) => _dal.UsuariosConComponente(componenteId);

        // ---- Patentes ----

        public int CrearPatente(string codigo, string nombre)
        {
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            nombre = (nombre ?? "").Trim();
            ValidarCodigo(codigo);
            ValidarNombre(nombre);
            if (_dal.ObtenerPorCodigo(codigo) != null)
                throw new ExcepcionNegocio($"Ya existe una patente con el codigo {codigo}.");

            var p = new Patente(codigo, nombre);
            Auditoria.AsignarCreacion(p);

            using (var uow = new UnidadDeTrabajo())
            {
                var id = _dal.AltaPatente(p);
                p.Id = id;
                _dal.ActualizarDVH(id, VerificadorIntegridad.CalcularDVH(p));
                VerificadorIntegridad.RecalcularDVVComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Patente",
                $"Alta Patente #{p.Id} {codigo} ({nombre})");
            return p.Id;
        }

        public void ActualizarPatente(int id, string codigo, string nombre)
        {
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            nombre = (nombre ?? "").Trim();
            ValidarCodigo(codigo);
            ValidarNombre(nombre);

            var patente = _dal.ObtenerComponente(id) as Patente;
            if (patente == null) throw new ExcepcionNegocio("La patente no existe.");
            // El codigo de una patente de sistema esta escrito en el codigo
            // fuente de las paginas: cambiarlo deja la pantalla inaccesible
            // para todos. El nombre, que es solo descriptivo, si se puede tocar.
            if (patente.EsSistema && !string.Equals(patente.Codigo, codigo, StringComparison.OrdinalIgnoreCase))
                throw new ExcepcionNegocio("No se puede cambiar el codigo de una patente del sistema.");

            var otra = _dal.ObtenerPorCodigo(codigo);
            if (otra != null && otra.Id != id)
                throw new ExcepcionNegocio($"Ya existe otra patente con el codigo {codigo}.");

            var codigoAnterior = patente.Codigo;
            patente.SetCodigo(codigo);
            patente.Nombre = nombre;
            Auditoria.AsignarModificacion(patente);
            patente.DVH = VerificadorIntegridad.CalcularDVH(patente);

            using (var uow = new UnidadDeTrabajo())
            {
                _dal.Actualizar(patente);
                VerificadorIntegridad.RecalcularDVVComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Patente",
                $"Modificacion Patente #{id}: {codigoAnterior} -> {codigo} ({nombre})");
        }

        // ---- Familias ----

        public int CrearFamilia(string nombre)
        {
            nombre = (nombre ?? "").Trim();
            ValidarNombre(nombre);
            if (_dal.ListarFamilias(incluirInactivos: true)
                    .Exists(f => string.Equals(f.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ExcepcionNegocio($"Ya existe una familia llamada {nombre}.");

            var familia = new Familia(nombre);
            Auditoria.AsignarCreacion(familia);

            using (var uow = new UnidadDeTrabajo())
            {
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
            nombre = (nombre ?? "").Trim();
            ValidarNombre(nombre);

            var arbol = _dal.ListarTodos(incluirInactivos: true);
            var familia = arbol.OfType<Familia>().FirstOrDefault(f => f.Id == id);
            if (familia == null) throw new ExcepcionNegocio("La familia no existe.");

            if (arbol.OfType<Familia>().Any(f => f.Id != id &&
                    string.Equals(f.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
                throw new ExcepcionNegocio($"Ya existe otra familia llamada {nombre}.");

            // Todas las validaciones del arbol resueltas antes de escribir nada.
            var deseados = (hijosIds ?? Enumerable.Empty<int>()).Distinct().ToList();
            foreach (var hijoId in deseados)
            {
                var hijo = arbol.FirstOrDefault(c => c.Id == hijoId);
                if (hijo == null)
                    throw new ExcepcionNegocio("Alguno de los componentes seleccionados ya no esta disponible.");
                ValidarVinculo(familia, hijo);
            }

            var actuales = familia.Hijos.Select(h => h.Id).ToList();
            var agregados = deseados.Except(actuales).ToList();
            var quitados = actuales.Except(deseados).ToList();

            // Una familia que tiene (o pasaria a tener) WEBMASTER solo la edita un webmaster.
            var tocaWebmaster = familia.TienePatente(BO_Usuario.PatenteWebmaster)
                || agregados.Any(h => arbol.First(c => c.Id == h).TienePatente(BO_Usuario.PatenteWebmaster));
            if (tocaWebmaster && !BO_Usuario.ActorEsWebmaster())
                throw new ExcepcionNegocio("Solo un webmaster puede modificar familias que incluyen la patente Webmaster.");
            var cambiaNombre = !string.Equals(familia.Nombre, nombre, StringComparison.Ordinal);
            var cambiaArbol = agregados.Count > 0 || quitados.Count > 0;

            // Las familias de fabrica (Administrador, Webmaster...) sostienen el acceso
            // al propio ABM: se les puede agregar, pero no renombrarlas ni sacarles nada.
            if (familia.EsSistema && (cambiaNombre || quitados.Count > 0))
                throw new ExcepcionNegocio("Las familias del sistema no se pueden renombrar ni quitarles componentes.");
            if (!cambiaNombre && !cambiaArbol) return;

            var nombreAnterior = familia.Nombre;
            familia.Nombre = nombre;
            Auditoria.AsignarModificacion(familia);
            familia.DVH = VerificadorIntegridad.CalcularDVH(familia);

            using (var uow = new UnidadDeTrabajo())
            {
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
                $"Modificacion Familia #{id} " +
                (cambiaNombre ? $"({nombreAnterior} -> {nombre})" : $"({nombre})") +
                $": +{agregados.Count} / -{quitados.Count} componentes");
        }

        // ---- Baja ----

        public void Baja(int id)
        {
            var componente = _dal.ObtenerComponente(id);
            if (componente == null) throw new ExcepcionNegocio("El componente no existe.");
            if (componente.EsSistema)
                throw new ExcepcionNegocio("Los componentes del sistema no se pueden dar de baja.");

            var familias = _dal.FamiliasQueContienen(id);
            if (familias.Count > 0)
                throw new ExcepcionNegocio(
                    "Antes de dar de baja hay que quitarlo de estas familias: " + string.Join(", ", familias) + ".");

            var usuarios = _dal.UsuariosConComponente(id);
            if (usuarios.Count > 0)
                throw new ExcepcionNegocio(
                    "Lo tienen asignado estos usuarios: " + string.Join(", ", usuarios) + ".");

            componente.Activo = false;
            Auditoria.AsignarModificacion(componente);
            var dvh = VerificadorIntegridad.CalcularDVH(componente);

            using (var uow = new UnidadDeTrabajo())
            {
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
                throw new ExcepcionNegocio("Una familia no puede contenerse a si misma.");

            if (hijo.ContieneA(familia.Id))
                throw new ExcepcionNegocio(
                    $"No se puede agregar {hijo.Nombre} a {familia.Nombre}: {hijo.Nombre} ya contiene a {familia.Nombre}.");

            if (!hijo.Activo)
                throw new ExcepcionNegocio($"{hijo.Nombre} esta dado de baja y no se puede asignar.");
        }

        private static void ValidarCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new ExcepcionNegocio("El codigo de la patente es requerido.");
            if (!FormatoCodigo.IsMatch(codigo))
                throw new ExcepcionNegocio(
                    "El codigo debe empezar con letra y tener entre 3 y 50 caracteres: mayusculas, numeros o guion bajo.");
        }

        private static void ValidarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ExcepcionNegocio("El nombre es requerido.");
            if (nombre.Length < 3 || nombre.Length > 100)
                throw new ExcepcionNegocio("El nombre debe tener entre 3 y 100 caracteres.");
        }
    }
}
