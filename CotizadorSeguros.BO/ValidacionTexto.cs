using System.Globalization;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Reglas comunes de los campos de texto. Antes cada BO controlaba solo que el
    // campo no estuviera vacio: el largo lo frenaba la base ("dato demasiado largo")
    // y se aceptaban nombres como "!!!!!!!!", emojis o caracteres de control (NUL,
    // BEL), que ademas rompian el export XML de clientes.
    internal static class ValidacionTexto
    {
        // Nombre de un registro (producto, cobertura, familia, marca...): largo acotado,
        // al menos una letra (o una letra o numero, si se permite), y nada de
        // caracteres de control, invisibles o emojis.
        internal static void ExigirNombre(string valor, string claveCampo, int min, int max, bool admiteSoloNumeros = false)
        {
            var texto = (valor ?? "").Trim();
            if (texto.Length < min || texto.Length > max || !TieneLetra(texto, admiteSoloNumeros) || TieneCaracteresInvalidos(texto, false))
                throw new ExcepcionNegocio(Textos.T("ERR_TEXTO_NOMBRE", Textos.T(claveCampo), min, max));
        }

        // Texto libre opcional (descripcion, motivo, direccion): hasta max caracteres,
        // admite saltos de linea pero no otros caracteres de control.
        internal static void ExigirTextoLibre(string valor, string claveCampo, int max)
        {
            if (string.IsNullOrEmpty(valor)) return;
            if (valor.Length > max || TieneCaracteresInvalidos(valor, true))
                throw new ExcepcionNegocio(Textos.T("ERR_TEXTO_LIBRE", Textos.T(claveCampo), max));
        }

        internal static bool TieneCaracteresInvalidos(string valor, bool admiteSaltos)
        {
            if (valor == null) return false;
            foreach (var c in valor)
            {
                if (admiteSaltos && (c == '\r' || c == '\n' || c == '\t')) continue;
                if (char.IsControl(c) || char.IsSurrogate(c)) return true;
                var categoria = char.GetUnicodeCategory(c);
                if (categoria == UnicodeCategory.Format || categoria == UnicodeCategory.PrivateUse
                    || categoria == UnicodeCategory.OtherNotAssigned || categoria == UnicodeCategory.LineSeparator
                    || categoria == UnicodeCategory.ParagraphSeparator)
                    return true;
            }
            return false;
        }

        private static bool TieneLetra(string texto, bool admiteNumeros)
        {
            foreach (var c in texto)
                if (char.IsLetter(c) || (admiteNumeros && c >= '0' && c <= '9')) return true;
            return false;
        }
    }
}
