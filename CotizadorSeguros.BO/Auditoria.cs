using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Quien esta operando (usuario, nombre, IP), visto desde la BO. Antes la BO
    // leia HttpContext.Session directamente (Auditoria, BO_Bitacora, BO_Usuario):
    // la capa de negocio quedaba atada a la web y no se podia usar ni probar sin
    // un request. Ahora la BO solo conoce esta interfaz; la GUI registra su
    // implementacion (la que lee la sesion) en Global.asax, Application_Start.
    public interface IContextoUsuario
    {
        int? UsuarioId { get; }
        string NombreUsuario { get; }
        string IpCliente { get; }
    }

    // Opcional, ademas de IContextoUsuario: si el pedido viene del propio servidor
    // (loopback y sin encabezados de proxy). Lo usa el alta del doble factor del
    // webmaster (M-02). Un proveedor que no lo implementa responde "no".
    public interface IContextoPedido
    {
        bool EsPedidoLocal { get; }
    }

    // Punto de acceso de la BO al contexto del usuario. Sin proveedor configurado
    // (hilos de fondo como BackupProgramado, pruebas, la semilla antes de configurar)
    // no hay usuario: todo devuelve null, igual que antes fuera de un request.
    public static class ContextoUsuario
    {
        private static volatile IContextoUsuario _proveedor;

        public static void Configurar(IContextoUsuario proveedor) => _proveedor = proveedor;

        // El proveedor configurado, para quien lo reemplaza por un rato y despues lo
        // restaura (la carga de datos de demo, que endosa como un usuario de la semilla).
        internal static IContextoUsuario Proveedor => _proveedor;

        public static int? UsuarioId => _proveedor?.UsuarioId;
        public static string NombreUsuario => _proveedor?.NombreUsuario;
        public static string IpCliente => _proveedor?.IpCliente;
        public static bool EsPedidoLocal => (_proveedor as IContextoPedido)?.EsPedidoLocal ?? false;
    }

    public static class Auditoria
    {
        public static int? UsuarioActual() => ContextoUsuario.UsuarioId;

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
