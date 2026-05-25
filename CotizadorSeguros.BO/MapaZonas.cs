using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;
using Newtonsoft.Json;

namespace CotizadorSeguros.BO
{
    /// <summary>
    /// Helper que arma el payload JSON consumido por el mapa Leaflet de zonas:
    /// - Diccionario de zonas con multiplicador, cantidad de clientes y flag de poligono.
    /// - GeoJSON con los poligonos rough (CABA, GBA, INTERIOR). RURAL queda como entrada
    ///   sin poligono porque no es una region geografica, son areas rurales dentro de
    ///   cualquier provincia.
    /// </summary>
    public static class MapaZonas
    {
        // Las claves que tienen poligono real en el GeoJSON (case-insensitive).
        private static readonly HashSet<string> ClavesConPoligono =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CABA", "GBA", "INTERIOR" };

        public static string ConstruirPayload(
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

            return JsonConvert.SerializeObject(payload);
        }

        // GeoJSON simplificado a ojo. Suficiente para demo; si se quiere mas resolucion,
        // reemplazar con .geojson real bajado del IGN / OpenStreetMap.
        private static object ConstruirGeoJson()
        {
            return new
            {
                type = "FeatureCollection",
                features = new object[]
                {
                    new
                    {
                        type = "Feature",
                        properties = new { zona = "CABA" },
                        geometry = new
                        {
                            type = "Polygon",
                            coordinates = new double[][][]
                            {
                                new double[][]
                                {
                                    new[] { -58.531, -34.541 },
                                    new[] { -58.335, -34.541 },
                                    new[] { -58.335, -34.705 },
                                    new[] { -58.531, -34.705 },
                                    new[] { -58.531, -34.541 }
                                }
                            }
                        }
                    },
                    new
                    {
                        type = "Feature",
                        properties = new { zona = "GBA" },
                        geometry = new
                        {
                            type = "Polygon",
                            coordinates = new double[][][]
                            {
                                new double[][]
                                {
                                    new[] { -58.85, -34.35 },
                                    new[] { -58.05, -34.35 },
                                    new[] { -58.05, -35.05 },
                                    new[] { -58.85, -35.05 },
                                    new[] { -58.85, -34.35 }
                                },
                                // hole = CABA, asi no se superpone visualmente
                                new double[][]
                                {
                                    new[] { -58.531, -34.541 },
                                    new[] { -58.335, -34.541 },
                                    new[] { -58.335, -34.705 },
                                    new[] { -58.531, -34.705 },
                                    new[] { -58.531, -34.541 }
                                }
                            }
                        }
                    },
                    new
                    {
                        type = "Feature",
                        properties = new { zona = "INTERIOR" },
                        geometry = new
                        {
                            type = "Polygon",
                            coordinates = new double[][][]
                            {
                                new double[][]
                                {
                                    new[] { -73.5, -22.0 },
                                    new[] { -53.5, -22.0 },
                                    new[] { -53.5, -27.0 },
                                    new[] { -53.5, -34.0 },
                                    new[] { -57.5, -38.5 },
                                    new[] { -62.0, -41.0 },
                                    new[] { -65.0, -45.0 },
                                    new[] { -67.5, -50.0 },
                                    new[] { -68.5, -55.5 },
                                    new[] { -72.5, -54.0 },
                                    new[] { -72.0, -48.0 },
                                    new[] { -71.5, -41.0 },
                                    new[] { -70.5, -36.0 },
                                    new[] { -69.5, -30.0 },
                                    new[] { -68.0, -25.0 },
                                    new[] { -73.5, -22.0 }
                                },
                                // hole = GBA, asi INTERIOR rodea pero no se superpone
                                new double[][]
                                {
                                    new[] { -58.85, -34.35 },
                                    new[] { -58.05, -34.35 },
                                    new[] { -58.05, -35.05 },
                                    new[] { -58.85, -35.05 },
                                    new[] { -58.85, -34.35 }
                                }
                            }
                        }
                    }
                }
            };
        }
    }
}
