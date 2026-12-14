using System;
using System.Data.SqlClient;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Nombres / codigos unicos de los catalogos (producto, cobertura, descuento, factor).
    // La base los controla con un UNIQUE que tambien cuenta las filas dadas de baja: sin
    // esto, repetir un nombre (o volver a cargar uno eliminado) terminaba en un "error
    // inesperado" que no decia que habia que corregir.
    internal static class Duplicados
    {
        // Hay otra fila activa con la misma clave: error de negocio que la nombra.
        public static ExcepcionNegocio Error(string clave) =>
            new ExcepcionNegocio(Textos.T("ERR_CATALOGO_DUPLICADO", clave));

        public static bool MismaClave(string a, string b) =>
            string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

        // Respaldo: si dos altas se cruzan, la segunda la rechaza el UNIQUE de la base.
        public static T Controlar<T>(string clave, Func<T> escritura)
        {
            try { return escritura(); }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601) { throw Error(clave); }
        }

        public static void Controlar(string clave, Action escritura) =>
            Controlar(clave, () => { escritura(); return 0; });

        // Reactivar y modificar en una sola transaccion: o quedan las dos o ninguna.
        public static void Reactivar(string clave, Action reactivar, Action modificar) => Controlar(clave, () =>
        {
            using (var uow = new UnidadDeTrabajo())
            {
                reactivar();
                modificar();
                uow.Confirmar();
            }
        });
    }
}
