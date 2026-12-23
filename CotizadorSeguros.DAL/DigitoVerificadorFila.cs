using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.DAL
{
    // DVH generico: SHA-256 de todas las columnas de la fila (menos el propio DVH),
    // en el orden de la tabla y tal como estan guardadas. Las columnas cifradas
    // entran como su texto cifrado (base64): cualquier cambio por fuera de la app,
    // incluso sobre un dato cifrado, cambia el DVH.
    //
    // Se usa en las tablas que no tienen un DVH "a medida" en el BO (catalogos,
    // tablas de detalle, bitacora, idiomas). Las tablas que ya lo tenian (Usuario,
    // Cliente, Poliza, ...) siguen con su calculo propio en VerificadorIntegridad.
    public static class DigitoVerificadorFila
    {
        // Tablas protegidas con DVH generico. Ademas de documentar la cobertura, es
        // la lista blanca de nombres que se concatenan en SQL (nunca vienen de input).
        public static readonly IReadOnlyList<string> TablasSelladas = new[]
        {
            "Producto", "TipoCobertura", "FactorRiesgo", "Descuento",
            "CotizacionVehiculo", "CotizacionDescuento", "FactorRiesgoCliente",
            "PolizaVehiculo", "EndosoPoliza", "EventoBitacora", "Idioma", "Traduccion",
            // 009: seguridad de usuarios
            "IntentoLogin", "BloqueoIp", "ChatbotRespuesta",
            // 010: incidencias y recuperacion de contrasena
            "Incidencia", "IncidenciaHistorial", "RecuperacionClave",
            // 011: parametros del sistema (umbrales de seguridad, sesion, backup)
            "Configuracion",
            // 012: sesiones activas (M-06)
            "SesionActiva",
            // 013: doble factor (M-02)
            "UsuarioDobleFactor", "CodigoRecuperacion",
            // 014: siniestros (M-01)
            "Siniestro", "SiniestroHistorial",
            // 015: cuotas (M-04)
            "Cuota",
            // 016: historial de cambios (M-05)
            "AuditoriaCambio"
        };

        // Tablas de registro: aceptan altas aunque su DVV no corresponda (las
        // modificaciones y las bajas se rechazan igual que en las demas). El alta se
        // encadena al DVV que habia, asi que no tapa nada, y rechazarla seria peor: con la
        // bitacora alterada no quedaria registro de lo que pasa despues, y con la sesion o
        // el doble factor alterados no podria entrar ni el webmaster a restaurar.
        private static readonly string[] TablasDeRegistro =
        {
            "EventoBitacora", "IntentoLogin", "BloqueoIp", "Incidencia", "IncidenciaHistorial",
            "SesionActiva", "UsuarioDobleFactor", "CodigoRecuperacion", "AuditoriaCambio"
        };

        internal static bool AceptaAltasAlterada(string tabla) => TablasDeRegistro.Contains(tabla);

        internal static void ValidarTabla(string tabla)
        {
            if (!TablasSelladas.Contains(tabla))
                throw new ArgumentException("Tabla sin DVH generico: " + tabla);
        }

        // Tablas con DVH "a medida" (calculado en VerificadorIntegridad). No se sellan
        // desde el DAL, pero sus escrituras se serializan con el mismo applock por
        // tabla que las selladas (ver BaseDAL.ConLockDeTabla).
        public static readonly IReadOnlyList<string> TablasDvhPropio = new[]
        {
            "Usuario", "Componente", "FamiliaHijo", "UsuarioComponente",
            "Cliente", "Vehiculo", "Cotizacion", "Poliza", "PolizaVersion"
        };

        // Lista blanca para el applock: cualquier tabla protegida, sellada o con DVH propio.
        internal static void ValidarTablaProtegida(string tabla)
        {
            if (!TablasSelladas.Contains(tabla) && !TablasDvhPropio.Contains(tabla))
                throw new ArgumentException("Tabla sin digito verificador: " + tabla);
        }

        public static string Calcular(DataRow fila)
        {
            var sb = new StringBuilder();
            foreach (DataColumn col in fila.Table.Columns)
            {
                if (string.Equals(col.ColumnName, "DVH", StringComparison.OrdinalIgnoreCase)) continue;
                sb.Append(Serializar(fila[col]));
                sb.Append('|');
            }
            return Sha256Hex(sb.ToString());
        }

        // Formato estable e independiente de la cultura del servidor: el DVH tiene
        // que dar igual al sellar y al verificar, aunque cambie el idioma del proceso.
        private static string Serializar(object valor)
        {
            if (valor == null || valor == DBNull.Value) return "";
            if (valor is byte[] bytes) return Convert.ToBase64String(bytes);
            if (valor is decimal d) return d.ToString("0.############################", CultureInfo.InvariantCulture);
            if (valor is DateTime f) return f.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
            if (valor is bool b) return b ? "1" : "0";
            return Convert.ToString(valor, CultureInfo.InvariantCulture);
        }

        // ---- DVV encadenado (tablas con DVH generico) ----
        // h0 = "" ; h_i = SHA-256(h_(i-1) + DVH_i), recorriendo las filas en orden de Id.
        // A diferencia del SHA-256 de todos los DVH concatenados, permite sumar una fila
        // nueva (la de Id mayor) en O(1): DVV_nuevo = SHA-256(DVV_anterior + DVH_nuevo).
        // Con eso, escribir en una bitacora de 30.000 eventos cuesta lo mismo que en una
        // de 100. El prefijo distingue este formato del anterior (concatenado).
        public const string PrefijoEncadenado = "v2:";

        public static string DvvEncadenado(IEnumerable<string> dvhs)
        {
            var h = "";
            foreach (var dvh in dvhs) h = Sha256Hex(h + (dvh ?? ""));
            return PrefijoEncadenado + h;
        }

        public static string Encadenar(string dvvAnterior, string dvhNuevo)
        {
            return PrefijoEncadenado + Sha256Hex(dvvAnterior.Substring(PrefijoEncadenado.Length) + (dvhNuevo ?? ""));
        }

        // Marca de la migracion 006: la tabla espera su baseline.
        public const string DvvPendiente = "PENDIENTE";

        // El DVV guardado corresponde a estos DVH (en orden de Id)? En cualquiera de los
        // dos formatos.
        public static bool DvvCoincide(string dvv, IEnumerable<string> dvhs)
        {
            if (dvv == null) return false;
            return EsEncadenado(dvv) ? dvv == DvvEncadenado(dvhs) : dvv == DvvConcatenado(dvhs);
        }

        public static bool EsEncadenado(string dvv)
        {
            return dvv != null && dvv.StartsWith(PrefijoEncadenado, StringComparison.Ordinal);
        }

        // Formato anterior (SHA-256 de los DVH concatenados). Solo para convertir las
        // bases que ya tenian DVV calculado asi (DAL_MigracionCifrado).
        internal static string DvvConcatenado(IEnumerable<string> dvhs)
        {
            return Sha256Hex(string.Concat(dvhs.Select(d => d ?? "")));
        }

        internal static string Sha256Hex(string texto)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(texto ?? string.Empty));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }
    }

    // Una fila de una tabla sellada, lista para comparar: el DVH guardado contra el
    // que da recalcularlo sobre los datos actuales.
    public class FilaIntegridad
    {
        public int Id { get; set; }
        public string DvhGuardado { get; set; }
        public string DvhCalculado { get; set; }
    }
}
