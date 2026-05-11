using System;
using System.Web;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public static class Auditoria
    {
        public static int? UsuarioActual()
        {
            var ctx = HttpContext.Current;
            if (ctx?.Session?["IdUsuario"] == null) return null;
            return (int)ctx.Session["IdUsuario"];
        }

        public static void AsignarCreacion<T>(T entidad) where T : IAuditable
        {
            entidad.FechaCreacion = DateTime.Now;
            entidad.CreadoPor = UsuarioActual();
            entidad.Activo = true;
        }

        public static void AsignarModificacion<T>(T entidad) where T : IAuditable
        {
            entidad.FechaModificacion = DateTime.Now;
            entidad.ModificadoPor = UsuarioActual();
        }
    }
}
