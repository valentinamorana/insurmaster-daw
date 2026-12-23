using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

namespace CotizadorSeguros.DAL
{
    // Que se registra en el historial de cambios (M-05): la lista cerrada de campos de cada
    // tabla. Una columna que no esta aca no se lee ni se guarda: por eso PasswordHash no
    // figura (una prueba controla que toda columna nueva este en Campos o en NoRegistrados).
    public static class HistorialDeCambios
    {
        public const string Configuracion = "Configuracion";

        // Los cifrados se descifran para comparar (el cifrado cambia en cada escritura) y se
        // vuelven a cifrar al guardar, como todos los valores del historial.
        internal static readonly Dictionary<string, string[]> Campos = new Dictionary<string, string[]>
        {
            ["Cliente"] = new[] { "Dni*", "Nombre*", "Apellido*", "FechaNacimiento", "Email*", "Telefono*", "Direccion*", "CodigoPostal*",
                                  "AntecedentesNegativos", "Validado", "RequiereAprobacionEspecial", "Activo" },
            ["Vehiculo"] = new[] { "ClienteId", "Patente", "Marca", "Modelo", "AnioFabricacion", "NumeroMotor*", "NumeroChasis*", "TipoVehiculo",
                                   "ValorMercado", "ValorAsegurado", "Validado", "Activo" },
            ["Usuario"] = new[] { "NombreUsuario", "Email*", "Bloqueado", "BloqueoManual", "DebeCambiarClave", "Activo" },
            ["Producto"] = new[] { "Nombre", "TipoSeguro", "PrimaBase", "EdadMinima", "EdadMaxima", "AnioMinimoVehiculo", "Descripcion*", "Activo" },
            ["TipoCobertura"] = new[] { "Nombre", "Tipo", "PorcentajePrima", "MontoFijo", "Franquicia", "LimiteCobertura", "SumaAsegurada",
                                        "PrimaBase", "Descripcion*", "Activo" },
            ["FactorRiesgo"] = new[] { "Tipo", "Clave", "Multiplicador", "Descripcion*", "Activo" },
            ["Descuento"] = new[] { "Codigo", "Nombre", "Tipo", "Valor", "ValorExtra", "MontoMinimo", "FechaInicioVigencia", "FechaFinVigencia",
                                    "RequiereAprobacion", "Descripcion*", "Activo" }
        };

        // Lo que a proposito no se registra: la contrasena, lo que cambia en cada login y las
        // columnas tecnicas.
        public static readonly string[] NoRegistrados =
        {
            "Id", "DVH", "FechaCreacion", "CreadoPor", "FechaModificacion", "ModificadoPor",
            "PasswordHash", "DniHash", "IntentosFallidos", "UltimoAcceso"
        };

        public static readonly IReadOnlyList<string> Tablas = Campos.Keys.Concat(new[] { Configuracion }).ToList();

        public static IEnumerable<string> CamposDe(string tabla) =>
            Campos.TryGetValue(tabla, out var c) ? c.Select(x => x.TrimEnd('*')) : Enumerable.Empty<string>();

        // Quien opera y desde donde: la DAL no conoce la sesion, los informa la BO
        // (ContextoUsuario).
        public static Func<int?> Usuario { get; set; } = () => null;
        public static Func<string> Ip { get; set; } = () => null;

        // Texto fijo, igual en todos los idiomas; la pantalla le da formato.
        internal static string Texto(object valor)
        {
            switch (valor)
            {
                case null: case DBNull _: return null;
                case DateTime f: return f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                case bool b: return b ? "True" : "False";
                default:
                    var t = Convert.ToString(valor, CultureInfo.InvariantCulture);
                    return t.Length == 0 ? null : t;   // vacio y sin dato son lo mismo
            }
        }
    }
}
