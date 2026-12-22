using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Ajax
{
    // A-01: consulta al padron desde el alta y la edicion de clientes, sin recargar
    // la pagina (Renaper.ashx + Scripts/renaper.js). Usa la misma interfaz de
    // identidad del RF-05 a traves de BO_Cliente.ConsultarIdentidad, que repite el
    // control de ABM_CLIENTE y deja la consulta en la bitacora.
    //
    // Lo que devuelve es solo una ayuda para completar el formulario: al guardar,
    // BO_Cliente.Guardar vuelve a consultar el DNI y es ella la que decide si el
    // cliente queda validado.
    public sealed class EndpointRenaper : EndpointAjax
    {
        // Pocas por minuto: el padron no se tiene que poder recorrer en masa.
        public const int Maximo = 20;

        protected override string Patente => BO_Cliente.PatenteAbm;
        protected override string ClaveLimite => "AjaxRenaper";
        public override int MaxPorMinuto => Maximo;

        protected override RespuestaAjax Atender(PedidoAjax p)
        {
            var dni = (p.Dato("dni") ?? "").Trim();
            if (dni.Length == 0) return Error(400, Textos.T("CLIENTES_MSG_RENAPER_SIN_DNI"));
            if (!BO_Cliente.DniValido(dni)) return Error(400, Textos.T("CLIENTES_VAL_DNI_FORMATO"));
            if (!Permitir(p)) return ErrorLimite();

            var resultado = new BO_Cliente().ConsultarIdentidad(dni, out var persona);
            var conDatos = persona != null
                && (resultado == ResultadoIdentidad.Verificada || resultado == ResultadoIdentidad.Fallecido);

            var cuerpo = new Dictionary<string, object>
            {
                { "estado", resultado.ToString() },
                { "encontrado", conDatos },
                { "fallecido", resultado == ResultadoIdentidad.Fallecido },
                { "mensaje", Mensaje(resultado) },
                { "nombre", conDatos ? persona.Nombre : "" },
                { "apellido", conDatos ? persona.Apellido : "" },
                // Para mostrar, con el formato del idioma (21/12/2026 o 12/21/2026)...
                { "fechaNacimiento", conDatos ? Formato.Fecha(persona.FechaNacimiento) : "" },
                // ...y para el campo del formulario, que siempre se carga AAAA/MM/DD.
                { "fechaNacimientoCampo", conDatos ? Formato.TextoFecha(persona.FechaNacimiento) : "" }
            };
            return Ok(cuerpo);
        }

        // Mismo texto que el postback de Clientes.aspx.
        public static string Mensaje(ResultadoIdentidad r)
        {
            switch (r)
            {
                case ResultadoIdentidad.Verificada: return Textos.T("CLIENTES_MSG_RENAPER_VERIFICADO");
                case ResultadoIdentidad.Fallecido: return Textos.T("CLIENTES_MSG_RENAPER_FALLECIDO");
                case ResultadoIdentidad.NoEncontrada: return Textos.T("CLIENTES_MSG_RENAPER_NO_ENCONTRADO");
                default: return Textos.T("CLIENTES_MSG_RENAPER_NO_DISPONIBLE");
            }
        }
    }
}
