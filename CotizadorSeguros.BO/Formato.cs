using System;
using System.Collections.Concurrent;
using System.Globalization;

namespace CotizadorSeguros.BO
{
    // Formato de fechas, numeros y moneda segun el idioma (RF-10 / D-06).
    //  - es: 21/12/2026, 21/12/2026 14:30, $ 1.234,56 (cultura es-AR)
    //  - en: 12/21/2026, 12/21/2026 2:30 PM, $1,234.56 (cultura en-US)
    //  - otro idioma: la cultura de su codigo si .NET la conoce; si no, la de es.
    // PaginaTraducible pone la cultura del idioma en el hilo del request, asi que
    // tambien siguen el idioma los DataFormatString de las grillas ({0:d}, {0:g},
    // {0:C2}, {0:N2}) y los textos con numeros de Textos.T.
    //
    // La CARGA de fechas sigue siendo AAAA/MM/DD en todos los idiomas (campos
    // data-fecha, Scripts/fechas.js, TryFecha): es inequivoca para un usuario en
    // espanol y otro en ingles (03/04 no se sabe si es marzo o abril). Para cargar
    // una fecha en un campo, TextoFecha.
    public static class Formato
    {
        public const string FormatoEntradaFecha = "yyyy/MM/dd";

        private static readonly ConcurrentDictionary<string, CultureInfo> _culturas =
            new ConcurrentDictionary<string, CultureInfo>(StringComparer.OrdinalIgnoreCase);

        public static CultureInfo CulturaDe(string codigoIdioma) =>
            _culturas.GetOrAdd(string.IsNullOrWhiteSpace(codigoIdioma) ? "es" : codigoIdioma.Trim(), Crear);

        private static CultureInfo Crear(string codigo)
        {
            CultureInfo baseCultura;
            if (codigo.Equals("es", StringComparison.OrdinalIgnoreCase)) baseCultura = CultureInfo.GetCultureInfo("es-AR");
            else if (codigo.Equals("en", StringComparison.OrdinalIgnoreCase)) baseCultura = CultureInfo.GetCultureInfo("en-US");
            else
            {
                try
                {
                    // Windows no rechaza un codigo desconocido ("zz"): arma una cultura generica.
                    if (Array.TrueForAll(CultureInfo.GetCultures(CultureTypes.AllCultures),
                            x => !x.Name.Equals(codigo, StringComparison.OrdinalIgnoreCase)))
                        throw new CultureNotFoundException(codigo);
                    baseCultura = CultureInfo.GetCultureInfo(codigo);
                    // Una cultura neutra ("pt") no formatea: se usa la especifica por defecto.
                    if (baseCultura.IsNeutralCulture) baseCultura = CultureInfo.CreateSpecificCulture(codigo);
                }
                catch (CultureNotFoundException) { baseCultura = CultureInfo.GetCultureInfo("es-AR"); }
            }
            var c = (CultureInfo)baseCultura.Clone();
            // Calendario gregoriano siempre (una cultura con otro calendario mostraria
            // otro año); si la cultura no lo admite, se usa la de es.
            if (!(c.DateTimeFormat.Calendar is GregorianCalendar))
            {
                var gregoriano = Array.Find(c.OptionalCalendars, x => x is GregorianCalendar);
                if (gregoriano != null) c.DateTimeFormat.Calendar = gregoriano;
                else return Crear("es");
            }
            if (codigo.Equals("es", StringComparison.OrdinalIgnoreCase) || c.Name == "es-AR")
            {
                c.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
                c.DateTimeFormat.ShortTimePattern = "HH:mm";
                c.DateTimeFormat.LongTimePattern = "HH:mm:ss";
                c.NumberFormat.CurrencySymbol = "$";
                c.NumberFormat.CurrencyPositivePattern = 2;   // "$ n"
                c.NumberFormat.CurrencyNegativePattern = 9;   // "-$ n"
            }
            return CultureInfo.ReadOnly(c);
        }

        public static CultureInfo Actual => CultureInfo.CurrentCulture;

        public static string Fecha(DateTime? d) => d?.ToString("d", Actual) ?? "";
        public static string FechaHora(DateTime? d) => d?.ToString("g", Actual) ?? "";
        public static string FechaHoraSegundos(DateTime? d) => d?.ToString("G", Actual) ?? "";
        public static string Moneda(decimal? v, int decimales = 2) => v?.ToString("C" + decimales, Actual) ?? "";
        public static string Numero(decimal? v, int decimales = 0) => v?.ToString("N" + decimales, Actual) ?? "";
        public static string Numero(int v) => v.ToString("N0", Actual);

        // Para cargar una fecha en un campo de texto data-fecha (siempre AAAA/MM/DD).
        public static string TextoFecha(DateTime? d) => d?.ToString(FormatoEntradaFecha, CultureInfo.InvariantCulture) ?? "";
    }
}
