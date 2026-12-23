using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Cuotas de las polizas (M-04). Tabla sellada con DVH generico.
    // Orden de los locks: quien escribe Poliza y Cuota en una transaccion toma primero el de
    // Poliza (BO_Poliza, BO_Cuota).
    public class DAL_Cuota : BaseDAL
    {
        private const string Tabla = "Cuota";

        private static readonly string Select = @"
            SELECT c.Id, c.PolizaId, c.Numero, c.FechaVencimiento, c.Importe, c.Estado, c.FechaPago, c.MedioPago,
                   p.NumeroPoliza, p.Estado AS EstadoPoliza, p.FechaCancelacion, "
            + Descifrar("cl.Apellido") + " + N', ' + " + Descifrar("cl.Nombre") + @" AS NombreCliente,
                   (SELECT COUNT(*) FROM Cuota t WHERE t.PolizaId = c.PolizaId) AS TotalCuotas
            FROM Cuota c
            JOIN Poliza p ON p.Id = c.PolizaId
            JOIN Cliente cl ON cl.Id = p.ClienteId";

        // Vencida y sin pagar al dia @Hoy, y todavia exigible (ver Cuota.EsExigible).
        private static readonly string Adeudada = @"
            c.Estado <> 'Pagada' AND c.FechaVencimiento < @Hoy AND p.Activo = 1
            AND (p.Estado NOT IN (" + (int)EstadoPoliza.Cancelada + ", " + (int)EstadoPoliza.Anulada + @")
                 OR c.FechaVencimiento <= CAST(p.FechaCancelacion AS DATE))";

        public void Alta(int polizaId, IEnumerable<Cuota> cuotas) => EscribirSellado(Tabla, () =>
        {
            var ids = new List<int>();
            foreach (var c in cuotas)
            {
                c.PolizaId = polizaId;
                c.Id = (int)EscribirEscalar(@"
                    INSERT INTO Cuota (PolizaId, Numero, FechaVencimiento, Importe, Estado)
                    OUTPUT INSERTED.Id VALUES (@P, @N, @V, @I, @E)",
                    new[]
                    {
                        Parametro("@P", polizaId), Parametro("@N", c.Numero),
                        Parametro("@V", c.FechaVencimiento.Date, SqlDbType.Date),
                        new SqlParameter("@I", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = c.Importe },
                        Parametro("@E", c.Estado.ToString())
                    });
                ids.Add(c.Id);
            }
            SellarAltas(Tabla, ids);
        });

        public int UltimoNumero(int polizaId) => Convert.ToInt32(EscribirEscalar(
            "SELECT ISNULL(MAX(Numero), 0) FROM Cuota WHERE PolizaId = @P", new[] { Parametro("@P", polizaId) }));

        // Deshacer una renovacion: se van sus cuotas (las posteriores a "desdeNumero").
        // Devuelve false, sin borrar nada, si alguna ya se pago.
        public bool EliminarPosteriores(int polizaId, int desdeNumero) => EscribirSellado(Tabla, () =>
        {
            SqlParameter[] P() => new[] { Parametro("@P", polizaId), Parametro("@N", desdeNumero) };
            const string filtro = " FROM Cuota WHERE PolizaId = @P AND Numero > @N";
            if (Convert.ToInt32(EscribirEscalar("SELECT COUNT(*)" + filtro + " AND Estado = 'Pagada'", P())) > 0) return false;
            ExigirDvvAlDia(Tabla);
            if (Escribir("DELETE" + filtro, P()) > 0) RecalcularDVV(Tabla);
            return true;
        });

        // Devuelve false si ya estaba pagada (doble clic, u otra persona la cobro).
        public bool Pagar(int id, MedioPago medio, DateTime fecha) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir("UPDATE Cuota SET Estado = 'Pagada', FechaPago = @F, MedioPago = @M WHERE Id = @Id AND Estado <> 'Pagada'",
                new[] { Parametro("@F", fecha), Parametro("@M", medio.ToString()), Parametro("@Id", id) });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            return true;
        });

        // Pasa a Vencida las pendientes con el vencimiento pasado. polizaId null: todas.
        public int MarcarVencidas(DateTime hoy, int? polizaId = null)
        {
            const string filtro = " FROM Cuota WHERE Estado = 'Pendiente' AND FechaVencimiento < @Hoy AND (@P IS NULL OR PolizaId = @P)";
            SqlParameter[] P() => new[] { Parametro("@Hoy", hoy.Date, SqlDbType.Date), Parametro("@P", polizaId, SqlDbType.Int) };
            // Sin el lock: casi siempre no hay nada que marcar (se llama al abrir una poliza).
            if (Leer("SELECT TOP 1 Id" + filtro, P()).Rows.Count == 0) return 0;
            return EscribirSellado(Tabla, () =>
            {
                var ids = new List<int>();
                foreach (DataRow r in Leer("SELECT Id" + filtro, P()).Rows) ids.Add((int)r["Id"]);
                if (ids.Count == 0) return 0;
                var lista = "Id IN (" + string.Join(",", ids) + ")";   // enteros: sin riesgo de inyeccion
                Escribir("UPDATE Cuota SET Estado = 'Vencida' WHERE " + lista);
                Sellar(Tabla, lista);
                return ids.Count;
            });
        }

        public Cuota ObtenerPorId(int id)
        {
            var t = Leer(Select + " WHERE c.Id = @Id", new[] { Parametro("@Id", id) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0]);
        }

        public List<Cuota> ListarPorPoliza(int polizaId) =>
            Lista(Leer(Select + " WHERE c.PolizaId = @P ORDER BY c.Numero", new[] { Parametro("@P", polizaId) }));

        public List<Cuota> ListarVencidas(DateTime hoy) =>
            Lista(Leer(Select + " WHERE " + Adeudada + " ORDER BY c.FechaVencimiento, p.NumeroPoliza, c.Numero",
                new[] { Parametro("@Hoy", hoy.Date, SqlDbType.Date) }));

        public int ContarVencidas(int polizaId, DateTime hoy) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM Cuota c JOIN Poliza p ON p.Id = c.PolizaId WHERE c.PolizaId = @P AND " + Adeudada,
            new[] { Parametro("@P", polizaId), Parametro("@Hoy", hoy.Date, SqlDbType.Date) }));

        // Tiene alguna cuota sin pagar vencida antes de "limite"?
        public bool TieneVencidasAntesDe(int polizaId, DateTime limite) => ContarVencidas(polizaId, limite) > 0;

        // Polizas que cubren (vigentes o renovadas, sin vencer) con una cuota vencida antes de "limite".
        public List<int> PolizasParaSuspender(DateTime hoy, DateTime limite)
        {
            var t = Leer(@"
                SELECT DISTINCT p.Id FROM Cuota c JOIN Poliza p ON p.Id = c.PolizaId
                WHERE c.Estado <> 'Pagada' AND c.FechaVencimiento < @Limite AND p.Activo = 1 AND p.FechaFin >= @Hoy
                  AND p.Estado IN (" + (int)EstadoPoliza.Vigente + ", " + (int)EstadoPoliza.Renovada + ") ORDER BY p.Id",
                new[] { Parametro("@Limite", limite.Date, SqlDbType.Date), Parametro("@Hoy", hoy.Date, SqlDbType.Date) });
            var ids = new List<int>();
            foreach (DataRow r in t.Rows) ids.Add((int)r["Id"]);
            return ids;
        }

        private static List<Cuota> Lista(DataTable t)
        {
            var lista = new List<Cuota>();
            foreach (DataRow r in t.Rows) lista.Add(Mapear(r));
            return lista;
        }

        private static Cuota Mapear(DataRow r) => new Cuota
        {
            Id = (int)r["Id"],
            PolizaId = (int)r["PolizaId"],
            Numero = (int)r["Numero"],
            FechaVencimiento = (DateTime)r["FechaVencimiento"],
            Importe = (decimal)r["Importe"],
            Estado = (EstadoCuota)Enum.Parse(typeof(EstadoCuota), (string)r["Estado"]),
            FechaPago = r["FechaPago"] as DateTime?,
            MedioPago = r["MedioPago"] == DBNull.Value ? (MedioPago?)null : (MedioPago)Enum.Parse(typeof(MedioPago), (string)r["MedioPago"]),
            NumeroPoliza = r["NumeroPoliza"] as string,
            NombreCliente = r["NombreCliente"] as string,
            EstadoPoliza = (EstadoPoliza)Convert.ToInt32(r["EstadoPoliza"]),
            FechaCancelacionPoliza = r["FechaCancelacion"] as DateTime?,
            TotalCuotas = (int)r["TotalCuotas"]
        };
    }
}
