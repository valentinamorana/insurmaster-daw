using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Consultas de los reportes (RF-08). Solo lectura y parametrizadas. Se descifra
    // solo lo que se muestra (zona del cliente, nombre en pólizas por vencer).
    public class DAL_Reportes : BaseDAL
    {
        public List<FilaCotizacionReporte> Cotizaciones(DateTime desde, DateTime hasta)
        {
            var t = Leer(@"SELECT Fecha, Estado, VigenteHasta FROM Cotizacion
                           WHERE Fecha >= @D AND Fecha < @H",
                new[] { Parametro("@D", desde), Parametro("@H", hasta) });
            var lista = new List<FilaCotizacionReporte>();
            foreach (DataRow r in t.Rows)
                lista.Add(new FilaCotizacionReporte
                {
                    Fecha = (DateTime)r["Fecha"],
                    Estado = (EstadoCotizacion)Convert.ToInt32(r["Estado"]),
                    VigenteHasta = (DateTime)r["VigenteHasta"]
                });
            return lista;
        }

        // Polizas emitidas en el periodo (sin las anuladas).
        public List<FilaPrimaReporte> Primas(DateTime desde, DateTime hasta)
        {
            var t = Leer(@"
                SELECT p.FechaCreacion, p.Prima, pr.Nombre AS Producto, tc.Nombre AS Cobertura,
                       " + Descifrar("c.CodigoPostal") + @" AS Zona
                FROM Poliza p
                JOIN Producto pr ON pr.Id = p.ProductoId
                JOIN TipoCobertura tc ON tc.Id = p.TipoCoberturaId
                JOIN Cliente c ON c.Id = p.ClienteId
                WHERE p.FechaCreacion >= @D AND p.FechaCreacion < @H AND p.Estado <> @Anulada",
                new[] { Parametro("@D", desde), Parametro("@H", hasta), Parametro("@Anulada", (int)EstadoPoliza.Anulada) });
            var lista = new List<FilaPrimaReporte>();
            foreach (DataRow r in t.Rows)
                lista.Add(new FilaPrimaReporte
                {
                    Fecha = (DateTime)r["FechaCreacion"],
                    Prima = (decimal)r["Prima"],
                    Producto = r["Producto"] as string,
                    Cobertura = r["Cobertura"] as string,
                    Zona = r["Zona"] as string
                });
            return lista;
        }

        // Vigentes que vencen entre hoy y hoy + dias.
        public List<PolizaPorVencer> PorVencer(DateTime hoy, int dias)
        {
            var t = Leer(@"
                SELECT p.Id, p.NumeroPoliza, p.FechaFin, p.Prima, pr.Nombre AS Producto,
                       " + Descifrar("c.Apellido") + " AS Apellido, " + Descifrar("c.Nombre") + @" AS Nombre
                FROM Poliza p
                JOIN Producto pr ON pr.Id = p.ProductoId
                JOIN Cliente c ON c.Id = p.ClienteId
                WHERE p.Estado = @Vigente AND p.Activo = 1 AND p.FechaFin >= @Hoy AND p.FechaFin <= @Hasta
                ORDER BY p.FechaFin, p.NumeroPoliza",
                new[] { Parametro("@Vigente", (int)EstadoPoliza.Vigente), Parametro("@Hoy", hoy.Date), Parametro("@Hasta", hoy.Date.AddDays(dias)) });
            var lista = new List<PolizaPorVencer>();
            foreach (DataRow r in t.Rows)
            {
                var fin = (DateTime)r["FechaFin"];
                lista.Add(new PolizaPorVencer
                {
                    Id = (int)r["Id"],
                    NumeroPoliza = (string)r["NumeroPoliza"],
                    FechaFin = fin,
                    Dias = (int)(fin.Date - hoy.Date).TotalDays,
                    Prima = (decimal)r["Prima"],
                    Producto = r["Producto"] as string,
                    Cliente = $"{r["Apellido"]}, {r["Nombre"]}"
                });
            }
            return lista;
        }

        public ReporteSeguridad Seguridad(DateTime desde, DateTime hasta, DateTime ahora, int maxIntentos)
        {
            // Un SqlParameter no se puede usar en dos comandos: uno nuevo por consulta.
            System.Data.SqlClient.SqlParameter[] P() => new[] { Parametro("@D", desde), Parametro("@H", hasta), Parametro("@Ahora", ahora), Parametro("@Max", maxIntentos) };
            var rep = new ReporteSeguridad();

            foreach (DataRow r in Leer(@"SELECT Motivo, COUNT(*) AS Cantidad FROM IntentoLogin
                                         WHERE Fecha >= @D AND Fecha < @H GROUP BY Motivo ORDER BY COUNT(*) DESC", P()).Rows)
                rep.IntentosPorResultado.Add(new GrupoReporte { Grupo = (string)r["Motivo"], Cantidad = Convert.ToInt32(r["Cantidad"]) });

            foreach (DataRow r in Leer(@"SELECT Estado, COUNT(*) AS Cantidad FROM Incidencia
                                         WHERE FechaDeteccion >= @D AND FechaDeteccion < @H GROUP BY Estado", P()).Rows)
                rep.IncidenciasPorEstado.Add(new GrupoReporte { Grupo = (string)r["Estado"], Cantidad = Convert.ToInt32(r["Cantidad"]) });

            var fila = Leer(@"
                SELECT
                    (SELECT COUNT(*) FROM IntentoLogin WHERE Fecha >= @D AND Fecha < @H
                        AND Motivo = 'ContrasenaIncorrecta' AND NumeroIntento = @Max) AS BloqueosUsuario,
                    (SELECT COUNT(*) FROM Usuario WHERE Bloqueado = 1 AND Activo = 1) AS Bloqueados,
                    (SELECT COUNT(*) FROM Usuario WHERE Bloqueado = 1 AND BloqueoManual = 1 AND Activo = 1) AS BloqueadosManual,
                    (SELECT COUNT(*) FROM BloqueoIp WHERE Desde >= @D AND Desde < @H) AS BloqueosIp,
                    (SELECT COUNT(*) FROM BloqueoIp WHERE Hasta > @Ahora) AS IpsAhora", P()).Rows[0];
            rep.BloqueosUsuarioAutomaticos = Convert.ToInt32(fila["BloqueosUsuario"]);
            rep.UsuariosBloqueadosAhora = Convert.ToInt32(fila["Bloqueados"]);
            rep.UsuariosBloqueadosManualAhora = Convert.ToInt32(fila["BloqueadosManual"]);
            rep.BloqueosIp = Convert.ToInt32(fila["BloqueosIp"]);
            rep.IpsBloqueadasAhora = Convert.ToInt32(fila["IpsAhora"]);
            return rep;
        }
    }
}
