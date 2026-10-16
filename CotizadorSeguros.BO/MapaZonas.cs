using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;
using Newtonsoft.Json;

namespace CotizadorSeguros.BO
{
    public static class MapaZonas
    {
        // Las claves que tienen poligono real en el GeoJSON (case-insensitive).
        private static readonly HashSet<string> ClavesConPoligono =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CABA", "GBA", "INTERIOR" };

        public static string ConstruirCarga(
            IEnumerable<FactorRiesgo> factoresZona,
            IDictionary<string, int> conteoPorZona)
        {
            var multiplicadores = factoresZona
                .Where(f => !string.IsNullOrEmpty(f.Clave))
                .GroupBy(f => f.Clave, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key.ToUpperInvariant(), g => g.First().Multiplicador,
                              StringComparer.OrdinalIgnoreCase);

            var conteosNorm = (conteoPorZona ?? new Dictionary<string, int>())
                .Where(kv => kv.Key != "(sin asignar)")
                .ToDictionary(kv => kv.Key.ToUpperInvariant(), kv => kv.Value,
                              StringComparer.OrdinalIgnoreCase);

            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var k in multiplicadores.Keys) claves.Add(k);
            foreach (var k in conteosNorm.Keys) claves.Add(k);

            var zonas = new Dictionary<string, object>();
            foreach (var clave in claves)
            {
                multiplicadores.TryGetValue(clave, out decimal mult);
                conteosNorm.TryGetValue(clave, out int cant);
                zonas[clave] = new
                {
                    multiplicador = multiplicadores.ContainsKey(clave) ? (decimal?)mult : null,
                    clientes = cant,
                    tienePoligono = ClavesConPoligono.Contains(clave)
                };
            }

            var payload = new
            {
                zonas,
                geojson = ConstruirGeoJson()
            };

            // Va dentro de un <script>: EscapeHtml escapa < > & ' para que una clave
            // cargada en el ABM (ej. "</script>") no pueda cerrar el script.
            return JsonConvert.SerializeObject(payload,
                new JsonSerializerSettings { StringEscapeHandling = StringEscapeHandling.EscapeHtml });
        }

        // ---- Geometria ----
        // Contorno de Argentina: Natural Earth (dominio publico), via
        // github.com/johan/world.geo.json (countries/ARG.geo.json). Ese contorno
        // cruza el Rio de la Plata en linea recta, asi que la costa del AMBA se
        // reemplaza por la de abajo, que es la misma que usan CABA y GBA: las tres
        // zonas encajan sin superponerse ni dejar huecos.
        // CABA sigue la costa, el Riachuelo y la Av. General Paz; GBA es el
        // conurbano (partidos del primer y segundo cordon). Coordenadas [lon, lat].

        // Continente desde el norte (Salta) bajando por el litoral hasta el delta.
        private static readonly double[,] ArgentinaHastaDelta = { { -64.9649, -22.0759 }, { -64.3770, -22.7981 }, { -63.9868, -21.9936 }, { -62.8465, -22.0350 }, { -62.6851, -22.2490 }, { -60.8466, -23.8807 }, { -60.0290, -24.0328 }, { -58.8071, -24.7715 }, { -57.7772, -25.1623 }, { -57.6337, -25.6037 }, { -58.6182, -27.1237 }, { -57.6098, -27.3959 }, { -56.4867, -27.5485 }, { -55.6958, -27.3878 }, { -54.7888, -26.6218 }, { -54.6253, -25.7393 }, { -54.1300, -25.5476 }, { -53.6283, -26.1249 }, { -53.6487, -26.9235 }, { -54.4907, -27.4748 }, { -55.1623, -27.8819 }, { -56.2909, -28.8528 }, { -57.6251, -30.2163 }, { -57.8749, -31.0166 }, { -58.1424, -32.0445 }, { -58.1326, -33.0406 }, { -58.3496, -33.2632 }, { -58.4271, -33.9095 } };

        // Desde Punta Indio por la costa atlantica, Patagonia y la cordillera
        // hasta cerrar en el norte. Se agregaron puntos de la costa bonaerense
        // (Villa Gesell, Mar Chiquita, Mar del Plata) que el contorno original salteaba.
        private static readonly double[,] ArgentinaDesdePuntaIndio = { { -57.2258, -35.2880 }, { -57.3624, -35.9774 }, { -56.7375, -36.4131 }, { -56.7883, -36.9016 }, { -56.9700, -37.2600 }, { -57.2500, -37.6000 }, { -57.5300, -38.0400 }, { -57.7492, -38.1839 }, { -59.2319, -38.7202 }, { -61.2374, -38.9284 }, { -62.3360, -38.8277 }, { -62.1258, -39.4241 }, { -62.3305, -40.1726 }, { -62.1460, -40.6769 }, { -62.7458, -41.0288 }, { -63.7705, -41.1668 }, { -64.7321, -40.8027 }, { -65.1180, -41.0643 }, { -64.9786, -42.0580 }, { -64.3034, -42.3590 }, { -63.7559, -42.0437 }, { -63.4581, -42.5631 }, { -64.3788, -42.8736 }, { -65.1818, -43.4954 }, { -65.3288, -44.5014 }, { -65.5653, -45.0368 }, { -66.5100, -45.0396 }, { -67.2938, -45.5519 }, { -67.5805, -46.3018 }, { -66.5971, -47.0339 }, { -65.6410, -47.2361 }, { -65.9851, -48.1333 }, { -67.1662, -48.6973 }, { -67.8161, -49.8697 }, { -68.7287, -50.2642 }, { -69.1385, -50.7325 }, { -68.8156, -51.7711 }, { -68.1500, -52.3500 }, { -68.5715, -52.2994 }, { -69.4984, -52.1428 }, { -71.9148, -52.0090 }, { -72.3294, -51.4260 }, { -72.3100, -50.6770 }, { -72.9757, -50.7415 }, { -73.3281, -50.3788 }, { -73.4154, -49.3184 }, { -72.6482, -48.8786 }, { -72.3312, -48.2442 }, { -72.4474, -47.7385 }, { -71.9173, -46.8848 }, { -71.5520, -45.5607 }, { -71.6593, -44.9737 }, { -71.2228, -44.7842 }, { -71.3298, -44.4075 }, { -71.7936, -44.2072 }, { -71.4641, -43.7876 }, { -71.9154, -43.4086 }, { -72.1489, -42.2549 }, { -71.7468, -42.0514 }, { -71.9157, -40.8323 }, { -71.6808, -39.8082 }, { -71.4135, -38.9160 }, { -70.8147, -38.5530 }, { -71.1186, -37.5768 }, { -71.1219, -36.6581 }, { -70.3648, -36.0051 }, { -70.3880, -35.1697 }, { -69.8173, -34.1936 }, { -69.8148, -33.2739 }, { -70.0744, -33.0912 }, { -70.5351, -31.3650 }, { -69.9190, -30.3363 }, { -70.0135, -29.3679 }, { -69.6561, -28.4591 }, { -69.0012, -27.5212 }, { -68.2955, -26.8993 }, { -68.5948, -26.5069 }, { -68.3860, -26.1850 }, { -68.4177, -24.5186 }, { -67.3284, -24.0253 }, { -66.9852, -22.9863 }, { -67.1067, -22.7359 }, { -66.2733, -21.8323 }, { -64.9649, -22.0759 } };

        private static readonly double[,] TierraDelFuego = { { -65.5000, -55.2000 }, { -66.4500, -55.2500 }, { -66.9599, -54.8968 }, { -67.5624, -54.8700 }, { -68.6333, -54.8695 }, { -68.6340, -52.6364 }, { -68.2500, -53.1000 }, { -67.7500, -53.8500 }, { -66.4500, -54.4500 }, { -65.0500, -54.7000 }, { -65.5000, -55.2000 } };

        // Costa del delta y zona norte, del limite con Escobar hasta Vicente Lopez / CABA.
        private static readonly double[,] CostaNorte =
        {
            { -58.7300, -34.3000 }, { -58.6500, -34.3400 }, { -58.5900, -34.3900 }, { -58.5400, -34.4300 },
            { -58.5050, -34.4650 }, { -58.4800, -34.5050 }, { -58.4625, -34.5268 }
        };

        // Costa de CABA, de Nunez a la boca del Riachuelo.
        private static readonly double[,] CostaCaba =
        {
            { -58.4625, -34.5268 }, { -58.4430, -34.5400 }, { -58.4250, -34.5530 }, { -58.4050, -34.5660 },
            { -58.3880, -34.5770 }, { -58.3700, -34.5880 }, { -58.3560, -34.5990 }, { -58.3380, -34.6140 },
            { -58.3400, -34.6290 }, { -58.3530, -34.6360 }
        };

        // Costa sur del conurbano, de la boca del Riachuelo hasta Berazategui / Ensenada.
        private static readonly double[,] CostaSur =
        {
            { -58.3530, -34.6360 }, { -58.3350, -34.6420 }, { -58.2900, -34.6650 }, { -58.2400, -34.7050 },
            { -58.1700, -34.7500 }, { -58.1000, -34.7900 }
        };

        // Costa de Ensenada y Magdalena hasta Punta Indio (sigue ArgentinaDesdePuntaIndio).
        private static readonly double[,] CostaHastaPuntaIndio =
        {
            { -57.9300, -34.8400 }, { -57.7000, -34.9400 }, { -57.5200, -35.0200 }
        };

        // Limite del conurbano tierra adentro, de Berazategui a Tigre / Escobar.
        private static readonly double[,] LimiteConurbano =
        {
            { -58.1000, -34.7900 }, { -58.1700, -34.8400 }, { -58.2800, -34.9200 }, { -58.4000, -34.9700 },
            { -58.5200, -34.9300 }, { -58.6600, -34.8800 }, { -58.8500, -34.8000 }, { -58.9300, -34.6800 },
            { -58.9800, -34.5600 }, { -58.9300, -34.4600 }, { -58.8300, -34.3800 }, { -58.7300, -34.3000 }
        };

        // Riachuelo y Av. General Paz: de la boca del Riachuelo hasta Nunez.
        private static readonly double[,] LimiteCaba =
        {
            { -58.3530, -34.6360 }, { -58.3650, -34.6420 }, { -58.3800, -34.6500 }, { -58.3950, -34.6560 },
            { -58.4120, -34.6600 }, { -58.4220, -34.6680 }, { -58.4400, -34.6750 }, { -58.4550, -34.6850 },
            { -58.4630, -34.7040 }, { -58.4810, -34.6900 }, { -58.5000, -34.6750 }, { -58.5170, -34.6620 },
            { -58.5290, -34.6500 }, { -58.5310, -34.6300 }, { -58.5280, -34.6150 }, { -58.5250, -34.6000 },
            { -58.5180, -34.5850 }, { -58.5050, -34.5730 }, { -58.4900, -34.5600 }, { -58.4800, -34.5480 },
            { -58.4700, -34.5380 }, { -58.4625, -34.5268 }
        };

        // Arma un anillo cerrado encadenando tramos (sin repetir el punto de union).
        private static double[][] Anillo(params (double[,] tramo, bool invertido)[] tramos)
        {
            var puntos = new List<double[]>();
            foreach (var (tramo, invertido) in tramos)
            {
                var n = tramo.GetLength(0);
                for (var k = 0; k < n; k++)
                {
                    var i = invertido ? n - 1 - k : k;
                    var p = new[] { tramo[i, 0], tramo[i, 1] };
                    var ultimo = puntos.Count > 0 ? puntos[puntos.Count - 1] : null;
                    if (ultimo != null && ultimo[0] == p[0] && ultimo[1] == p[1]) continue;
                    puntos.Add(p);
                }
            }
            if (puntos.Count > 0 && (puntos[0][0] != puntos[puntos.Count - 1][0] || puntos[0][1] != puntos[puntos.Count - 1][1]))
                puntos.Add(new[] { puntos[0][0], puntos[0][1] });
            return puntos.ToArray();
        }

        private static object Zona(string clave, string tipo, object coordenadas) => new
        {
            type = "Feature",
            properties = new { zona = clave },
            geometry = new { type = tipo, coordinates = coordenadas }
        };

        private static object ConstruirGeoJson()
        {
            // CABA: costa + Riachuelo/General Paz.
            var caba = Anillo((CostaCaba, false), (LimiteCaba, false));

            // GBA: rodea a CABA por General Paz y el Riachuelo (sin hueco).
            var gba = Anillo((CostaNorte, true), (LimiteConurbano, true), (CostaSur, true), (LimiteCaba, false));

            // AMBA (GBA + CABA) por su borde exterior: es el hueco del interior.
            var amba = Anillo((CostaNorte, false), (CostaCaba, false), (CostaSur, false), (LimiteConurbano, false));

            // Argentina continental con la costa del AMBA detallada.
            var continente = Anillo(
                (ArgentinaHastaDelta, false), (CostaNorte, false), (CostaCaba, false), (CostaSur, false),
                (CostaHastaPuntaIndio, false), (ArgentinaDesdePuntaIndio, false));

            return new
            {
                type = "FeatureCollection",
                features = new[]
                {
                    Zona("INTERIOR", "MultiPolygon", new[]
                    {
                        new[] { continente, amba },
                        new[] { Anillo((TierraDelFuego, false)) }
                    }),
                    Zona("GBA", "Polygon", new[] { gba }),
                    Zona("CABA", "Polygon", new[] { caba })
                }
            };
        }
    }
}
