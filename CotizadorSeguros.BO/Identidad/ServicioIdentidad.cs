using System;
using System.Diagnostics;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Identidad
{
    // Punto unico de consulta de identidad para la BO y la GUI. La implementacion se
    // registra al arrancar (Global.asax), como ContextoUsuario. Sin registrar, usa el
    // padron simulado en memoria (pruebas, procesos sin servicio web).
    public static class ServicioIdentidad
    {
        private static volatile IServicioIdentidad _servicio;

        public static void Configurar(IServicioIdentidad servicio) => _servicio = servicio;

        private static IServicioIdentidad Actual => _servicio ?? PadronSimulado.Instancia;

        // Clasifica un DNI: verificado, no encontrado, fallecido o sin servicio.
        // "persona" es null si el servicio fallo.
        public static ResultadoIdentidad Consultar(string dni, out PersonaIdentidad persona)
        {
            persona = null;
            try
            {
                persona = Actual.ConsultarPersona(dni);
                if (persona == null || !persona.Encontrada) return ResultadoIdentidad.NoEncontrada;
                return persona.Fallecido ? ResultadoIdentidad.Fallecido : ResultadoIdentidad.Verificada;
            }
            catch (Exception ex)
            {
                Trace.TraceError("[Identidad] " + ex.GetType().Name + ": " + ex.Message);
                persona = null;
                return ResultadoIdentidad.SinServicio;
            }
        }

        public static ResultadoIdentidad Consultar(string dni) => Consultar(dni, out _);
    }
}
