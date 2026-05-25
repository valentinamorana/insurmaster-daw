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
            if (ctx?.Handler == null) return null;
            return ctx.Session?["IdUsuario"] is int id ? (int?)id : null;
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
