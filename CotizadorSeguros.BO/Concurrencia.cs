using System.Globalization;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Control de concurrencia optimista de los ABM. Antes, si dos usuarios editaban
    // el mismo registro, ganaba el ultimo que guardaba y pisaba sin aviso lo que el
    // otro habia cambiado. Ahora la pantalla guarda la "version" del registro al
    // abrirlo (la fecha de ultima modificacion, que actualiza toda escritura, baja
    // incluida) y al guardar la BO la compara con la de la base: si cambio, rechaza.
    public static class Concurrencia
    {
        public static string Version(IAuditable entidad) =>
            entidad == null ? "" : (entidad.FechaModificacion ?? entidad.FechaCreacion).Ticks.ToString(CultureInfo.InvariantCulture);

        // Sin version leida (alta, semilla, tests) no hay nada que comparar.
        public static void Exigir(IAuditable guardado, string versionLeida)
        {
            if (string.IsNullOrEmpty(versionLeida)) return;
            if (guardado == null || Version(guardado) != versionLeida)
                throw new ExcepcionNegocio(Textos.T("ERR_REGISTRO_MODIFICADO"));
        }
    }
}
