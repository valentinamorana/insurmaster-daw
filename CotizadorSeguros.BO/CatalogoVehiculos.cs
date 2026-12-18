using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace CotizadorSeguros.BO
{
    // Catalogo de sugerencias del alta de vehiculos: marca -> modelos mas comunes
    // en Argentina. Solo alimenta las listas del formulario (datalist); no restringe
    // nada: el usuario puede tipear una marca o un modelo que no este aca, y la
    // validacion sigue siendo la de BO_Vehiculo.
    //
    // Va en el codigo (no en una tabla) a proposito. Todos los valores tienen que
    // pasar las expresiones regulares de Vehiculos.aspx: letras, numeros, espacio,
    // punto y guion. Honda tiene autos y motos bajo una sola entrada.
    public static class CatalogoVehiculos
    {
        private static readonly Dictionary<string, string[]> _modelosPorMarca =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // ---- Autos y utilitarios ----
            { "Volkswagen",    new[] { "Gol", "Polo", "Virtus", "Vento", "T-Cross", "Nivus", "Taos", "Amarok" } },
            { "Toyota",        new[] { "Etios", "Yaris", "Corolla", "Corolla Cross", "Hilux", "SW4", "RAV4" } },
            { "Ford",          new[] { "Ka", "Fiesta", "Focus", "EcoSport", "Territory", "Ranger", "Maverick", "Bronco Sport" } },
            { "Chevrolet",     new[] { "Onix", "Prisma", "Cruze", "Tracker", "Spin", "Equinox", "S10" } },
            { "Fiat",          new[] { "Mobi", "Palio", "Argo", "Cronos", "Pulse", "Fastback", "Strada", "Toro" } },
            { "Renault",       new[] { "Kwid", "Sandero", "Stepway", "Logan", "Duster", "Kangoo", "Oroch", "Alaskan" } },
            { "Peugeot",       new[] { "208", "2008", "308", "408", "3008", "Partner" } },
            { "Citroën",       new[] { "C3", "C3 Aircross", "C4 Cactus", "C4 Lounge", "Basalt", "Berlingo" } },
            { "Nissan",        new[] { "March", "Versa", "Sentra", "Kicks", "X-Trail", "Frontier" } },
            { "Jeep",          new[] { "Renegade", "Compass", "Commander", "Wrangler", "Grand Cherokee" } },
            { "Hyundai",       new[] { "Grand i10", "HB20", "Creta", "Tucson", "Santa Fe" } },
            { "Kia",           new[] { "Picanto", "Rio", "Cerato", "Seltos", "Sportage", "Sorento" } },
            { "Mercedes-Benz", new[] { "Clase A", "Clase C", "Clase E", "GLA", "GLC", "Sprinter" } },
            { "BMW",           new[] { "Serie 1", "Serie 3", "Serie 5", "X1", "X3", "X5" } },
            { "Audi",          new[] { "A1", "A3", "A4", "Q2", "Q3", "Q5" } },

            // ---- Autos y motos ----
            { "Honda",         new[] { "City", "Civic", "HR-V", "CR-V", "Wave 110", "CG 150 Titan", "XR 150L", "CB 190R" } },

            // ---- Motos ----
            { "Yamaha",        new[] { "Crypton 110", "YBR 125", "FZ 25", "XTZ 250", "MT-03" } },
            { "Motomel",       new[] { "Blitz 110", "Max 110", "S2 150", "Skua 150", "Strato 150" } }
        };

        private static readonly string[] _marcas =
            _modelosPorMarca.Keys.OrderBy(m => m, StringComparer.CurrentCultureIgnoreCase).ToArray();

        private static string _json;

        // Marcas en orden alfabetico.
        public static IReadOnlyList<string> Marcas => _marcas;

        // Modelos de la marca (sin distinguir mayusculas). Vacio si no esta en el catalogo.
        public static IReadOnlyList<string> ModelosDe(string marca)
        {
            string[] modelos;
            if (marca != null && _modelosPorMarca.TryGetValue(marca.Trim(), out modelos))
                return modelos;
            return new string[0];
        }

        // Catalogo completo como objeto JSON { "Marca": ["Modelo", ...] }. Va dentro
        // de un <script>: EscapeHtml escapa < > & ' (igual que MapaZonas). No cambia
        // en tiempo de ejecucion, asi que se serializa una sola vez.
        public static string ComoJson()
        {
            var json = _json;
            if (json == null)
            {
                var ordenado = _marcas.ToDictionary(m => m, m => _modelosPorMarca[m]);
                json = JsonConvert.SerializeObject(ordenado,
                    new JsonSerializerSettings { StringEscapeHandling = StringEscapeHandling.EscapeHtml });
                _json = json;
            }
            return json;
        }
    }
}
