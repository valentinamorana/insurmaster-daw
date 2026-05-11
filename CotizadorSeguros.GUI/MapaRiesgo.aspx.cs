using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Newtonsoft.Json;

namespace CotizadorSeguros.GUI
{
    public partial class MapaRiesgo : System.Web.UI.Page
    {
        private readonly BO_Cliente _boCliente = new BO_Cliente();
        private readonly BO_FactorRiesgo _boFactor = new BO_FactorRiesgo();

        public string ZonasJson { get; private set; } = "{}";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ZonasJson = ConstruirPayload();
        }

        private string ConstruirPayload()
        {
            // 1. Factores configurados (CABA, GBA, INTERIOR, RURAL, ...). Vienen de FactorRiesgo tipo Zona.
            var factores = _boFactor.ListarPorTipo(TipoFactor.Zona)
                                    .ToDictionary(x => x.Clave.ToUpperInvariant(), x => x.Multiplicador);

            // 2. Clientes activos contados por clave de zona (los que tienen CodigoPostal asignado).
            var conteos = _boCliente.ConteoPorZona();

            // 3. Que poligonos tenemos dibujados (matchea con properties.zona del GeoJSON).
            var poligonosDibujados = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CABA", "GBA", "INTERIOR"
            };

            // 4. Union de claves: todas las que aparecen en factores + las que aparecen en clientes.
            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var k in factores.Keys) claves.Add(k);
            foreach (var k in conteos.Keys.Where(x => x != "(sin asignar)")) claves.Add(k);

            var zonas = new Dictionary<string, object>();
            foreach (var clave in claves)
            {
                factores.TryGetValue(clave, out decimal mult);
                conteos.TryGetValue(clave, out int cant);
                zonas[clave] = new
                {
                    multiplicador = factores.ContainsKey(clave) ? (decimal?)mult : null,
                    clientes = cant,
                    tienePoligono = poligonosDibujados.Contains(clave)
                };
            }

            var payload = new
            {
                zonas = zonas,
                geojson = ConstruirGeoJson()
            };

            return JsonConvert.SerializeObject(payload);
        }

        // GeoJSON simplificado a ojo. Suficiente para demo; si despues quieren mas resolucion,
        // se reemplaza con un .geojson real bajado del IGN / OpenStreetMap.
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
