using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // ABM de idiomas y traducciones + cache de diccionarios. El patron Observer
    // (quien esta escuchando el idioma actual y como se le avisa) vive en
    // SujetoIdioma; aca solo hay reglas de negocio y persistencia.
    public class BO_Idioma
    {
        private static readonly Regex FormatoCodigo = new Regex("^[a-z][a-z-]{1,4}$");
        private static readonly Regex FormatoClave = new Regex("^[A-Za-z0-9_-]{2,100}$");

        // Clave -> Texto por idioma. Las paginas se traducen en cada request, asi
        // que sin esto cada pantalla iria a la base una vez por control.
        private static readonly ConcurrentDictionary<int, Dictionary<string, string>> _cache =
            new ConcurrentDictionary<int, Dictionary<string, string>>();
        private static volatile List<Idioma> _activos;

        private readonly DAL_Idioma _dal = new DAL_Idioma();
        private readonly DAL_Traduccion _dalTraduccion = new DAL_Traduccion();

        // ---- Cache ----

        public static List<Idioma> ListarActivos()
        {
            var activos = _activos;
            if (activos == null)
            {
                activos = new DAL_Idioma().Listar();
                _activos = activos;
            }
            return activos;
        }

        public static Idioma ObtenerDefectoCacheado() =>
            ListarActivos().FirstOrDefault(i => i.EsDefecto) ?? ListarActivos().FirstOrDefault();

        public static Dictionary<string, string> Diccionario(int idiomaId)
        {
            return _cache.GetOrAdd(idiomaId, id => new DAL_Traduccion().Diccionario(id));
        }

        public static void InvalidarCache(int? idiomaId = null)
        {
            _activos = null;
            if (idiomaId.HasValue) _cache.TryRemove(idiomaId.Value, out _);
            else _cache.Clear();
        }

        // ---- Idiomas ----

        public List<Idioma> Listar(bool incluirInactivos = false) => _dal.Listar(incluirInactivos);
        public Idioma ObtenerPorId(int id) => _dal.ObtenerPorId(id);
        public Dictionary<int, KeyValuePair<int, int>> ContarTraducciones() => _dal.ContarTraducciones();

        // Devuelve la cantidad de traducciones copiadas del idioma defecto. Van con
        // "*" al final: es la marca de que el texto todavia hay que traducirlo.
        public int Alta(Idioma idioma, out int copiadas)
        {
            Normalizar(idioma);
            Validar(idioma);
            if (_dal.ObtenerPorCodigo(idioma.Codigo) != null)
                throw new ExcepcionNegocio($"Ya existe un idioma con el codigo {idioma.Codigo}.");

            var defecto = _dal.ObtenerDefecto();
            var esPrimero = !_dal.Listar(incluirInactivos: true).Any();
            var pedirDefecto = idioma.EsDefecto || esPrimero;
            idioma.EsDefecto = false;
            Auditoria.AsignarCreacion(idioma);

            copiadas = 0;
            using (var uow = new UnidadDeTrabajo())
            {
                _dal.Alta(idioma);

                if (defecto != null)
                {
                    var origen = _dalTraduccion.ListarPorIdioma(defecto.Id);
                    var copias = origen.Select(t => new Traduccion(idioma.Id, t.Clave, t.Texto + Traduccion.MarcaPendiente, t.Modulo)
                    {
                        CreadoPor = idioma.CreadoPor
                    }).ToList();
                    _dalTraduccion.AltaVarias(copias);
                    copiadas = copias.Count;
                }

                if (pedirDefecto) _dal.EstablecerDefecto(idioma.Id, idioma.CreadoPor);
                uow.Confirmar();
            }
            idioma.EsDefecto = pedirDefecto;

            InvalidarCache();
            BO_Bitacora.LogAlta("Idioma", $"Alta Idioma #{idioma.Id} {idioma.Codigo} ({idioma.Nombre}), {copiadas} traducciones copiadas");
            return idioma.Id;
        }

        public void Modificar(Idioma idioma)
        {
            Normalizar(idioma);
            Validar(idioma);
            var guardado = _dal.ObtenerPorId(idioma.Id);
            if (guardado == null) throw new ExcepcionNegocio("El idioma no existe.");

            var otro = _dal.ObtenerPorCodigo(idioma.Codigo);
            if (otro != null && otro.Id != idioma.Id)
                throw new ExcepcionNegocio($"Ya existe otro idioma con el codigo {idioma.Codigo}.");

            if (guardado.EsDefecto && !idioma.EsDefecto)
                throw new ExcepcionNegocio("Para quitar el defecto, marca otro idioma como defecto.");
            if (guardado.EsDefecto && !idioma.Activo)
                throw new ExcepcionNegocio("El idioma por defecto no se puede desactivar.");
            if (idioma.EsDefecto && !idioma.Activo)
                throw new ExcepcionNegocio("Un idioma inactivo no puede ser el defecto.");

            var pasaADefecto = idioma.EsDefecto && !guardado.EsDefecto;
            idioma.EsDefecto = guardado.EsDefecto;
            Auditoria.AsignarModificacion(idioma);

            using (var uow = new UnidadDeTrabajo())
            {
                _dal.Modificar(idioma);
                if (pasaADefecto) _dal.EstablecerDefecto(idioma.Id, idioma.ModificadoPor);
                uow.Confirmar();
            }
            idioma.EsDefecto = guardado.EsDefecto || pasaADefecto;

            InvalidarCache();
            BO_Bitacora.LogModificacion("Idioma", $"Modificacion Idioma #{idioma.Id} {idioma.Codigo} ({idioma.Nombre})");
        }

        public void EstablecerDefecto(int id)
        {
            var idioma = _dal.ObtenerPorId(id);
            if (idioma == null) throw new ExcepcionNegocio("El idioma no existe.");
            if (!idioma.Activo) throw new ExcepcionNegocio("Un idioma inactivo no puede ser el defecto.");
            if (idioma.EsDefecto) return;

            _dal.EstablecerDefecto(id, Auditoria.UsuarioActual());
            InvalidarCache();
            BO_Bitacora.LogModificacion("Idioma", $"Idioma por defecto: #{id} {idioma.Codigo} ({idioma.Nombre})");
        }

        public void Baja(int id)
        {
            var idioma = _dal.ObtenerPorId(id);
            if (idioma == null) throw new ExcepcionNegocio("El idioma no existe.");
            if (idioma.EsDefecto) throw new ExcepcionNegocio("El idioma por defecto no se puede dar de baja.");

            _dal.Baja(id, Auditoria.UsuarioActual());
            InvalidarCache();
            BO_Bitacora.LogBaja("Idioma", $"Baja Idioma #{id} {idioma.Codigo} ({idioma.Nombre})");
        }

        // ---- Traducciones ----

        public List<Traduccion> ListarTraducciones(int idiomaId, string modulo = null, string texto = null)
        {
            IEnumerable<Traduccion> lista = _dalTraduccion.ListarPorIdioma(idiomaId);
            if (!string.IsNullOrWhiteSpace(modulo))
                lista = lista.Where(t => string.Equals(t.Modulo, modulo, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(texto))
            {
                var buscado = texto.Trim();
                lista = lista.Where(t =>
                    t.Clave.IndexOf(buscado, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Texto.IndexOf(buscado, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            return lista.ToList();
        }

        public Traduccion ObtenerTraduccion(int id) => _dalTraduccion.ObtenerPorId(id);
        public List<string> ListarModulos() => _dalTraduccion.ListarModulos();

        public int AltaTraduccion(Traduccion t)
        {
            Normalizar(t);
            Validar(t);
            if (_dal.ObtenerPorId(t.IdiomaId) == null) throw new ExcepcionNegocio("El idioma no existe.");
            if (_dalTraduccion.Obtener(t.IdiomaId, t.Clave) != null)
                throw new ExcepcionNegocio($"Ya existe la clave {t.Clave} en este idioma.");

            t.FechaCreacion = DateTime.Now;
            t.CreadoPor = Auditoria.UsuarioActual();
            var id = _dalTraduccion.Alta(t);

            InvalidarCache(t.IdiomaId);
            BO_Bitacora.LogAlta("Traduccion", $"Alta Traduccion #{id} [{t.Clave}] idioma #{t.IdiomaId}");
            return id;
        }

        public void ModificarTraduccion(Traduccion t)
        {
            Normalizar(t);
            Validar(t);
            var guardada = _dalTraduccion.ObtenerPorId(t.Id);
            if (guardada == null) throw new ExcepcionNegocio("La traduccion no existe.");

            var otra = _dalTraduccion.Obtener(guardada.IdiomaId, t.Clave);
            if (otra != null && otra.Id != t.Id)
                throw new ExcepcionNegocio($"Ya existe la clave {t.Clave} en este idioma.");

            t.IdiomaId = guardada.IdiomaId;
            t.FechaModificacion = DateTime.Now;
            t.ModificadoPor = Auditoria.UsuarioActual();
            _dalTraduccion.Modificar(t);

            InvalidarCache(t.IdiomaId);
            BO_Bitacora.LogModificacion("Traduccion", $"Modificacion Traduccion #{t.Id} [{t.Clave}] idioma #{t.IdiomaId}");
        }

        public void EliminarTraduccion(int id)
        {
            var t = _dalTraduccion.ObtenerPorId(id);
            if (t == null) throw new ExcepcionNegocio("La traduccion no existe.");

            _dalTraduccion.Eliminar(id);
            InvalidarCache(t.IdiomaId);
            BO_Bitacora.LogBaja("Traduccion", $"Baja Traduccion #{id} [{t.Clave}] idioma #{t.IdiomaId}");
        }

        // ---- Validaciones ----

        private static void Normalizar(Idioma i)
        {
            i.Codigo = (i.Codigo ?? "").Trim().ToLowerInvariant();
            i.Nombre = (i.Nombre ?? "").Trim();
        }

        private static void Validar(Idioma i)
        {
            if (!FormatoCodigo.IsMatch(i.Codigo))
                throw new ExcepcionNegocio("El codigo debe tener entre 2 y 5 letras (se admite guion), por ejemplo es, en o pt-br.");
            if (i.Nombre.Length < 2 || i.Nombre.Length > 50)
                throw new ExcepcionNegocio("El nombre debe tener entre 2 y 50 caracteres.");
        }

        private static void Normalizar(Traduccion t)
        {
            t.Clave = (t.Clave ?? "").Trim();
            t.Texto = (t.Texto ?? "").Trim();
            t.Modulo = string.IsNullOrWhiteSpace(t.Modulo) ? null : t.Modulo.Trim().ToUpperInvariant();
        }

        private static void Validar(Traduccion t)
        {
            if (!FormatoClave.IsMatch(t.Clave))
                throw new ExcepcionNegocio("La clave debe tener entre 2 y 100 caracteres: letras, numeros, guion o guion bajo.");
            if (t.Texto.Length == 0 || t.Texto.Length > 500)
                throw new ExcepcionNegocio("El texto debe tener entre 1 y 500 caracteres.");
            // Los textos se inyectan en las pantallas; nada de markup.
            if (t.Texto.IndexOf('<') >= 0)
                throw new ExcepcionNegocio("El texto no puede contener el caracter <.");
            if (t.Modulo != null && t.Modulo.Length > 50)
                throw new ExcepcionNegocio("El modulo no puede superar los 50 caracteres.");
        }
    }
}
