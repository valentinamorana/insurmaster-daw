using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_FactorRiesgo
    {
        // Auditoria A-04: la pagina ya controla la patente; la BO la repite.
        public const string PatenteAbm = CodigoPatente.AbmFactor;

        private readonly DAL_FactorRiesgo _dal = new DAL_FactorRiesgo();

        public List<FactorRiesgo> Listar()
        {
            return _dal.Listar();
        }

        public List<FactorRiesgo> ListarPorTipo(TipoFactor tipo)
        {
            return _dal.ListarPorTipo(tipo);
        }

        public FactorRiesgo Buscar(TipoFactor tipo, string clave)
        {
            return _dal.Buscar(tipo, clave);
        }

        public FactorRiesgo ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
        }

        public int Alta(FactorRiesgo f)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            Normalizar(f);
            Validar(f);
            var anterior = _dal.Listar(incluirInactivos: true).FirstOrDefault(x => x.Tipo == f.Tipo && Duplicados.MismaClave(x.Clave, f.Clave));
            if (anterior != null && anterior.Activo) throw Duplicados.Error(f.Clave);
            // Dado de baja antes con el mismo nombre: se reactiva con los datos nuevos
            // (igual que clientes y usuarios).
            if (anterior != null)
            {
                f.Id = anterior.Id;
                f.Activo = true;
                Auditoria.AsignarModificacion(f);
                Duplicados.Reactivar(f.Clave, () => _dal.Reactivar(f.Id), () => _dal.Modificar(f));
                BO_Bitacora.LogAlta("FactorRiesgo", $"Reactivación FactorRiesgo #{f.Id} {f.Clave}");
                return f.Id;
            }
            Auditoria.AsignarCreacion(f);
            var id = Duplicados.Controlar(f.Clave, () => _dal.Alta(f));
            BO_Bitacora.LogAlta("FactorRiesgo", $"Alta FactorRiesgo #{id} {f.Tipo} clave={f.Clave} mult={f.Multiplicador}");
            return id;
        }

        public void Modificar(FactorRiesgo f, string versionLeida = null)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            Normalizar(f);
            Validar(f);
            Concurrencia.Exigir(_dal.ObtenerPorId(f.Id), versionLeida);
            Auditoria.AsignarModificacion(f);
            Duplicados.Controlar(f.Clave, () => _dal.Modificar(f));
            BO_Bitacora.LogModificacion("FactorRiesgo", $"Modificación FactorRiesgo #{f.Id} {f.Tipo} clave={f.Clave} mult={f.Multiplicador}");
        }

        public void Baja(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("FactorRiesgo", $"Baja FactorRiesgo #{id}");
        }

        // Tipos cuya clave es un rango numerico ("18-25", "66+"): el calculo de la
        // prima busca el rango que contiene la edad / antiguedad (BO_Cotizacion.TryParseRango).
        private static bool EsTipoRango(TipoFactor tipo) =>
            tipo == TipoFactor.Edad || tipo == TipoFactor.AntiguedadVehiculo;

        // Tipos cuya clave es un codigo: el calculo la compara tal cual contra el dato
        // del cliente / vehiculo, que se guarda en mayusculas (CABA, SUV, CON_OBS).
        private static bool EsTipoCodigo(TipoFactor tipo) =>
            tipo == TipoFactor.Zona || tipo == TipoFactor.TipoVehiculo || tipo == TipoFactor.Historial;

        // Deja la clave como la busca el calculo. Estaba en el code-behind de
        // FactoresRiesgo.aspx: cualquier otro alta (semilla, otra pantalla) podia
        // guardar "caba" o " SUV" y el factor no se encontraba nunca.
        private static void Normalizar(FactorRiesgo f)
        {
            if (f == null) return;
            var clave = (f.Clave ?? string.Empty).Trim();
            if (EsTipoCodigo(f.Tipo)) clave = clave.ToUpperInvariant();
            // En los rangos y antecedentes los espacios no significan nada: "18 - 25" es "18-25".
            if (EsTipoRango(f.Tipo) || f.Tipo == TipoFactor.Antecedentes)
                clave = new string(clave.Where(ch => !char.IsWhiteSpace(ch)).ToArray());
            f.Clave = clave;
            f.Descripcion = string.IsNullOrWhiteSpace(f.Descripcion) ? null : f.Descripcion.Trim();
        }

        private void Validar(FactorRiesgo f)
        {
            if (string.IsNullOrWhiteSpace(f.Clave)) throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE"));
            if (f.Multiplicador <= 0) throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_MULTIPLICADOR"));
            // El tipo llega de un campo oculto: un numero cualquiera se guardaba como tipo.
            if (!Enum.IsDefined(typeof(TipoFactor), f.Tipo)) throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_TIPO"));
            ValidacionTexto.ExigirTextoLibre(f.Descripcion, "CAMPO_DESCRIPCION", 500);
            // Zonas y tipos de vehiculo son codigos (CABA, SEDAN...): aparecen en los
            // combos de clientes y vehiculos.
            if ((f.Tipo == TipoFactor.Zona || f.Tipo == TipoFactor.TipoVehiculo)
                && !System.Text.RegularExpressions.Regex.IsMatch(f.Clave, "^[A-Za-z0-9_]{2,50}$"))
                throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE_FORMATO"));

            // La clave tiene que tener el formato que entiende el calculo de la prima:
            // antes una clave mal escrita ("18_25", "66 o mas") se guardaba sin error y
            // el calculo la ignoraba en silencio (el factor quedaba en 1).
            if (EsTipoRango(f.Tipo))
            {
                if (!BO_Cotizacion.TryParseRango(f.Clave, out var min, out var max))
                    throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE_RANGO", f.Clave));

                // Dos rangos que se pisan: el calculo toma el primero que encuentra y el
                // otro no se aplica nunca para las edades / antiguedades en comun.
                var superpuesto = _dal.ListarPorTipo(f.Tipo)
                    .Where(x => x.Id != f.Id)
                    .FirstOrDefault(x => BO_Cotizacion.TryParseRango(x.Clave, out var xMin, out var xMax)
                        && min <= (xMax ?? int.MaxValue) && xMin <= (max ?? int.MaxValue));
                if (superpuesto != null)
                    throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_RANGO_SUPERPUESTO", f.Clave, superpuesto.Clave));
            }
            else if (f.Tipo == TipoFactor.Antecedentes)
            {
                // El calculo busca exactamente "0", "1", ... o "4+" (BO_Cotizacion.ClaveAntecedentes):
                // cualquier otra clave ("5", "2-3") nunca se aplicaria.
                var tope = BO_Cotizacion.SiniestrosTope;
                var valida = f.Clave == BO_Cotizacion.ClaveAntecedentes(tope)
                    || (int.TryParse(f.Clave, System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out var n)
                        && n < tope && f.Clave == BO_Cotizacion.ClaveAntecedentes(n));
                if (!valida)
                    throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE_ANTECEDENTES", f.Clave, tope - 1, tope));
            }
            else if (f.Tipo == TipoFactor.Historial)
            {
                // Solo existen estas dos (ver BO_Cotizacion.CalcularFactorCliente).
                if (f.Clave != ClaveHistorialLimpio && f.Clave != ClaveHistorialConObs)
                    throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE_HISTORIAL", f.Clave));
            }
        }

        // Claves de historial que busca BO_Cotizacion.CalcularFactorCliente.
        internal const string ClaveHistorialLimpio = "LIMPIO";
        internal const string ClaveHistorialConObs = "CON_OBS";
    }
}
