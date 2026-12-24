using System;
using System.Linq;
using System.Net;

namespace CotizadorSeguros.BO
{
    // IP real del cliente (RF-03). Unico lugar donde se decide: lo usan la bitacora,
    // el registro de intentos y el bloqueo por IP, via ContextoUsuario.IpCliente.
    //
    // CF-Connecting-IP solo vale si el pedido llega desde el propio equipo (el tunel
    // de Cloudflare corre en el servidor y se conecta por loopback). Desde cualquier
    // otro origen ese encabezado lo pone quien quiera: si se le creyera, un atacante
    // podria cambiar de "IP" en cada intento y esquivar el bloqueo, o hacer bloquear
    // la IP de otro.
    public static class IpCliente
    {
        public const string EncabezadoCloudflare = "CF-Connecting-IP";

        public static string Resolver(string remoteAddr, string cfConnectingIp)
        {
            var remota = Normalizar(remoteAddr);
            if (remota != null && EsLoopback(remota))
            {
                var reenviada = Normalizar(cfConnectingIp);
                if (reenviada != null) return reenviada;
            }
            return remota;
        }

        // Encabezados que agrega un proxy. Con el tunel de Cloudflare la conexion tambien
        // llega desde loopback, pero con CF-Connecting-IP: eso no es un pedido local.
        public static readonly string[] EncabezadosDeProxy =
            { EncabezadoCloudflare, "X-Forwarded-For", "Forwarded", "X-Real-IP", "X-Forwarded-Host" };

        // Local = la conexion viene de loopback y no la reenvio un proxy. Cualquier
        // encabezado de reenvio (aunque traiga basura) lo descarta.
        public static bool EsPedidoLocal(string remoteAddr, Func<string, string> encabezado)
        {
            if (encabezado == null) throw new ArgumentNullException(nameof(encabezado));
            var remota = Normalizar(remoteAddr);
            return remota != null && EsLoopback(remota) && EncabezadosDeProxy.All(e => encabezado(e) == null);
        }

        public static bool EsLoopback(string ip) =>
            IPAddress.TryParse(ip, out var direccion) && IPAddress.IsLoopback(direccion);

        // Una IP valida en su forma canonica (IPv4 mapeada a IPv6 pasa a IPv4), o null.
        // Lo que no es una IP no se usa: el encabezado podria traer cualquier texto.
        public static string Normalizar(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return null;
            var texto = ip.Trim();
            if (texto.Length > 64 || !IPAddress.TryParse(texto, out var direccion)) return null;
            if (direccion.IsIPv4MappedToIPv6) direccion = direccion.MapToIPv4();
            if (direccion.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6) direccion.ScopeId = 0;
            return direccion.ToString().ToLowerInvariant();
        }
    }
}
