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
    }
}
