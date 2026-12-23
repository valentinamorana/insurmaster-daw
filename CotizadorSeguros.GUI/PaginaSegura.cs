using System;
using System.Linq;

namespace CotizadorSeguros.GUI
{
    // Pagina que exige sesion y al menos una de las patentes declaradas. La
    // traduccion (observer del idioma) la hereda de PaginaTraducible.
    public abstract class PaginaSegura : PaginaTraducible
    {
        // Patentes que habilitan esta pagina. Alcanza con tener una.
        protected abstract string[] PatentesRequeridas { get; }

        // Filtros de los listados: el termino de busqueda tiene que aparecer en alguno
        // de los campos (sin distinguir mayusculas). Termino vacio = sin filtro.
        protected static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        protected override void VerificarAcceso()
        {
            if (!SesionSeguridad.HaySesion)
            {
                DenegarAcceso("Login.aspx");
                return;
            }

            // A-01: con el cambio de contrasena pendiente, solo se puede ir a cambiarla.
            if (SesionSeguridad.DebeCambiarClave && !(this is CambiarClave))
            {
                DenegarAcceso("CambiarClave.aspx");
                return;
            }

            var requeridas = PatentesRequeridas;
            if (requeridas != null && requeridas.Length > 0 &&
                !requeridas.Any(SesionSeguridad.TienePatente))
            {
                DenegarAcceso("Default.aspx");
                return;
            }
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);

        // ---- Numeros con decimales en los formularios ----
        // El sitio corre en es-AR (se muestra "$ 1.234,56") pero los formularios
        // parseaban con cultura invariante, donde la coma es separador de miles:
        // "7,5" se guardaba como 75 y "1000,50" como 100050, y el punto lo
        // rechazaba el validador. Ahora se acepta coma o punto como separador
        // decimal y no se aceptan separadores de miles, asi no hay dos lecturas
        // posibles de lo que se tipeo.
        private static readonly System.Text.RegularExpressions.Regex FormatoDecimal =
            new System.Text.RegularExpressions.Regex(@"^[0-9]{1,12}([.,][0-9]{1,4})?$");

        protected static bool TryDecimal(string texto, out decimal valor)
        {
            valor = 0m;
            var limpio = (texto ?? "").Trim();
            if (!FormatoDecimal.IsMatch(limpio)) return false;
            return decimal.TryParse(limpio.Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture, out valor);
        }

        // Id de un campo oculto (HfId, HfCotId...): se puede editar desde el navegador.
        // Si no es un numero no negativo, el mensaje es claro en vez de "error inesperado".
        protected int LeerId(string valor)
        {
            if (int.TryParse((valor ?? "").Trim(), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out var id)) return id;
            throw new CotizadorSeguros.Entity.ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
        }

        protected static decimal? LeerDecimal(string texto) =>
            TryDecimal(texto, out var valor) ? valor : (decimal?)null;

        // Para volver a cargar un valor en una caja de texto: con coma, como se
        // muestra en el resto del sitio. Las cajas type="number" necesitan punto
        // (lo exige el navegador): para esas, TextoDecimalNumber.
        protected static string TextoDecimal(decimal? valor, string formato = "0.00") =>
            valor?.ToString(formato, System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        protected static string TextoDecimalNumber(decimal? valor, string formato = "0.####") =>
            valor?.ToString(formato, System.Globalization.CultureInfo.InvariantCulture);

        // Rango de un decimal (CustomValidator con data-min / data-max). Reemplaza
        // al RangeValidator Type="Double", que lee el numero segun la cultura.
        protected void ValidarRangoDecimal(object source, System.Web.UI.WebControls.ServerValidateEventArgs args)
        {
            var validador = (System.Web.UI.WebControls.CustomValidator)source;
            var invariante = System.Globalization.CultureInfo.InvariantCulture;
            var min = decimal.Parse(validador.Attributes["data-min"], invariante);
            var max = decimal.Parse(validador.Attributes["data-max"], invariante);
            // Si no es un numero, el error lo informa el validador de formato.
            args.IsValid = !TryDecimal(args.Value, out var valor) || (valor >= min && valor <= max);
        }

        // Compara el control validado contra otro (data-otro) con data-operador
        // LessThanEqual / GreaterThanEqual. Si alguno no es numero, no opina.
        protected void ValidarComparacionDecimal(object source, System.Web.UI.WebControls.ServerValidateEventArgs args)
        {
            var validador = (System.Web.UI.WebControls.CustomValidator)source;
            var otro = validador.NamingContainer.FindControl(validador.Attributes["data-otro"]) as System.Web.UI.WebControls.TextBox;
            if (otro == null || !TryDecimal(args.Value, out var valor) || !TryDecimal(otro.Text, out var referencia))
            {
                args.IsValid = true;
                return;
            }
            args.IsValid = validador.Attributes["data-operador"] == "GreaterThanEqual" ? valor >= referencia : valor <= referencia;
        }
    }
}
