using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Cache read-only de los catalogos (doc seccion 1.11.4 - modo degradado).
    // Se prima al arrancar la app desde Global.asax.Application_Start y se
    // actualiza en cada Listar() exitoso de los BO. Si la BD se cae, los BO
    // siguen sirviendo la ultima copia conocida y marcan BdDisponible = false.
    public static class CacheCatalogos
    {
        private static readonly object _sync = new object();
        private static List<Producto> _productos = new List<Producto>();
        private static List<TipoCobertura> _coberturas = new List<TipoCobertura>();
        private static List<FactorRiesgo> _factores = new List<FactorRiesgo>();
        private static List<Descuento> _descuentos = new List<Descuento>();
        private static DateTime? _ultimaActualizacionOk;
        private static bool _bdDisponible = true;

        public static DateTime? UltimaActualizacionOk
        {
            get { lock (_sync) { return _ultimaActualizacionOk; } }
        }

        public static bool BdDisponible
        {
            get { lock (_sync) { return _bdDisponible; } }
        }

        public static List<Producto> Productos
        {
            get { lock (_sync) { return new List<Producto>(_productos); } }
            set
            {
                lock (_sync)
                {
                    _productos = value ?? new List<Producto>();
                    _ultimaActualizacionOk = DateTime.Now;
                    _bdDisponible = true;
                }
            }
        }

        public static List<TipoCobertura> Coberturas
        {
            get { lock (_sync) { return new List<TipoCobertura>(_coberturas); } }
            set
            {
                lock (_sync)
                {
                    _coberturas = value ?? new List<TipoCobertura>();
                    _ultimaActualizacionOk = DateTime.Now;
                    _bdDisponible = true;
                }
            }
        }

        public static List<FactorRiesgo> Factores
        {
            get { lock (_sync) { return new List<FactorRiesgo>(_factores); } }
            set
            {
                lock (_sync)
                {
                    _factores = value ?? new List<FactorRiesgo>();
                    _ultimaActualizacionOk = DateTime.Now;
                    _bdDisponible = true;
                }
            }
        }

        public static List<Descuento> Descuentos
        {
            get { lock (_sync) { return new List<Descuento>(_descuentos); } }
            set
            {
                lock (_sync)
                {
                    _descuentos = value ?? new List<Descuento>();
                    _ultimaActualizacionOk = DateTime.Now;
                    _bdDisponible = true;
                }
            }
        }

        public static void MarcarBdCaida(string motivo)
        {
            lock (_sync) { _bdDisponible = false; }
            Trace.TraceWarning("[CacheCatalogos] BD marcada como no disponible: " + motivo);
        }

        // Primer pre-warm al arrancar la app. Tolerante a fallos: si la BD
        // esta caida al boot, la cache queda vacia y BdDisponible = false,
        // pero la app igual arranca.
        public static void Refrescar()
        {
            try { Productos   = new DAL_Producto().Listar(); }      catch (SqlException ex) { MarcarBdCaida("Productos: " + ex.Message); }
            try { Coberturas  = new DAL_TipoCobertura().Listar(); } catch (SqlException ex) { MarcarBdCaida("Coberturas: " + ex.Message); }
            try { Factores    = new DAL_FactorRiesgo().Listar(); }  catch (SqlException ex) { MarcarBdCaida("Factores: " + ex.Message); }
            try { Descuentos  = new DAL_Descuento().Listar(); }     catch (SqlException ex) { MarcarBdCaida("Descuentos: " + ex.Message); }
        }
    }
}
