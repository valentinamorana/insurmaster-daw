using System;
using System.Globalization;

namespace CotizadorSeguros.BO
{
    // Atajo para los textos que la BO arma para el usuario (mensajes de
    // ExcepcionNegocio, motivos de endoso, PDF). Se traducen al idioma del
    // request en el momento de generarlos; las claves y su texto de fabrica
    // estan en TraduccionesSemilla. Lo que va solo a la bitacora NO pasa por
    // aca: es un dato registrado, no un texto de pantalla.
    internal static class Textos
    {
        internal static string T(string clave, params object[] args) =>
            SujetoIdioma.Actual.Traducir(clave, args);

        // Fechas y montos para el usuario, con la cultura del idioma del request
        // (la pone la pagina: es 21/12/2026 y $ 1.234,56, en 12/21/2026 y $1,234.56).
        internal static string Fecha(DateTime d) => d.ToString("d", CultureInfo.CurrentCulture);
        internal static string FechaHora(DateTime d) => d.ToString("g", CultureInfo.CurrentCulture);
        internal static string FechaHoraSegundos(DateTime d) => d.ToString("G", CultureInfo.CurrentCulture);
        internal static string Moneda(decimal v) => v.ToString("C2", CultureInfo.CurrentCulture);
    }
}
