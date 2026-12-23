using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Siniestros y su historial (M-01). Las dos tablas son selladas con DVH generico; la
    // descripcion y los comentarios van cifrados.
    public class DAL_Siniestro : BaseDAL
    {
        private const string Tabla = "Siniestro";
        private const string TablaHistorial = "SiniestroHistorial";

        // Los que cuentan como antecedente del cliente.
        private const string EstadosQueCuentan = "('Aprobado', 'Pagado')";

        private static readonly string ColumnasSelect = @"
            s.Id, s.Numero, s.ClienteId, "
            + Descifrar("c.Apellido") + " + N', ' + " + Descifrar("c.Nombre") + @" AS NombreCliente,
            s.PolizaId, p.NumeroPoliza, s.VehiculoId, v.Patente, s.FechaOcurrencia, s.FechaDenuncia, s.Tipo, "
            + ColumnaDescifrada("s.Descripcion") + @",
            s.MontoEstimado, s.MontoAprobado, s.Estado, s.EsHistorico";

        private const string From = @"
            FROM Siniestro s
            INNER JOIN Cliente c ON c.Id = s.ClienteId
            LEFT JOIN Poliza p ON p.Id = s.PolizaId
            LEFT JOIN Vehiculo v ON v.Id = s.VehiculoId";

        // Alta con el numero del dia y la primera entrada del historial. Con el lock de la
        // tabla tomado: dos altas en paralelo no repiten numero ni duplican la denuncia.
        // Devuelve 0 si ya hay un siniestro sin rechazar de la misma poliza, vehiculo,
        // fecha y tipo (doble clic, o denunciado antes por otra persona).
        public int Alta(Siniestro s, int? usuario, string comentario) => EscribirSellado(Tabla, () =>
        {
            if (!s.EsHistorico && Convert.ToInt32(EscribirEscalar(@"
                    SELECT COUNT(*) FROM Siniestro
                    WHERE PolizaId = @P AND VehiculoId = @V AND FechaOcurrencia = @F AND Tipo = @T AND Estado <> 'Rechazado'",
                    new[]
                    {
                        Parametro("@P", s.PolizaId), Parametro("@V", s.VehiculoId),
                        Parametro("@F", s.FechaOcurrencia.Date, SqlDbType.Date), Parametro("@T", s.Tipo.ToString())
                    })) > 0) return 0;

            var prefijo = "SIN-" + s.FechaDenuncia.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-";
            var delDia = Convert.ToInt32(EscribirEscalar(
                "SELECT COUNT(*) FROM Siniestro WHERE Numero LIKE @P + '%'",
                new[] { Parametro("@P", prefijo, SqlDbType.NVarChar, 20) }));
            s.Numero = prefijo + (delDia + 1).ToString("000", CultureInfo.InvariantCulture);

            var id = (int)EscribirEscalar(@"
                INSERT INTO Siniestro (Numero, ClienteId, PolizaId, VehiculoId, FechaOcurrencia, FechaDenuncia,
                    Tipo, Descripcion, MontoEstimado, MontoAprobado, Estado, EsHistorico)
                OUTPUT INSERTED.Id
                VALUES (@Numero, @Cliente, @Poliza, @Vehiculo, @Ocurrencia, @Denuncia,
                    @Tipo, " + Cifrar("@Descripcion") + @", @Estimado, @Aprobado, @Estado, @Historico)",
                new[]
                {
                    Parametro("@Numero", s.Numero, SqlDbType.NVarChar, 20),
                    Parametro("@Cliente", s.ClienteId),
                    Parametro("@Poliza", s.PolizaId, SqlDbType.Int),
                    Parametro("@Vehiculo", s.VehiculoId, SqlDbType.Int),
                    Parametro("@Ocurrencia", s.FechaOcurrencia.Date, SqlDbType.Date),
                    Parametro("@Denuncia", s.FechaDenuncia),
                    Parametro("@Tipo", s.Tipo.ToString()),
                    Parametro("@Descripcion", s.Descripcion ?? "", SqlDbType.NVarChar, -1),
                    Monto("@Estimado", s.MontoEstimado), Monto("@Aprobado", s.MontoAprobado),
                    Parametro("@Estado", s.Estado.ToString()),
                    Parametro("@Historico", s.EsHistorico)
                });
            s.Id = id;
            SellarAlta(Tabla, id);
            AltaHistorial(id, s.FechaDenuncia, usuario, null, s.Estado, comentario);
            return id;
        });

        // Cambio de estado con su comentario. montoAprobado null conserva el que habia.
        // Devuelve false si el estado ya no era "anterior" (otro lo cambio mientras tanto).
        public bool CambiarEstado(int id, EstadoSiniestro anterior, EstadoSiniestro nuevo, decimal? montoAprobado,
                                  DateTime fecha, int? usuario, string comentario) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir(@"
                UPDATE Siniestro SET Estado = @Nuevo, MontoAprobado = ISNULL(@Monto, MontoAprobado)
                WHERE Id = @Id AND Estado = @Anterior",
                new[]
                {
                    Parametro("@Nuevo", nuevo.ToString()), Parametro("@Anterior", anterior.ToString()),
                    Monto("@Monto", montoAprobado), Parametro("@Id", id)
                });
            if (filas == 0) return false;
            SellarFila(Tabla, id);
            AltaHistorial(id, fecha, usuario, anterior, nuevo, comentario);
            return true;
        });

        // El historial es otra tabla sellada: su lock se toma dentro de la misma transaccion.
        private void AltaHistorial(int siniestroId, DateTime fecha, int? usuario, EstadoSiniestro? anterior,
                                   EstadoSiniestro nuevo, string comentario) => EscribirSellado(TablaHistorial, () =>
        {
            var id = (int)EscribirEscalar(@"
                INSERT INTO SiniestroHistorial (SiniestroId, Fecha, UsuarioId, EstadoAnterior, EstadoNuevo, Comentario)
                OUTPUT INSERTED.Id
                VALUES (@Sin, @Fecha, @Usuario, @Anterior, @Nuevo, " + Cifrar("@Comentario") + ")",
                new[]
                {
                    Parametro("@Sin", siniestroId), Parametro("@Fecha", fecha),
                    Parametro("@Usuario", usuario, SqlDbType.Int),
                    Parametro("@Anterior", anterior?.ToString(), SqlDbType.NVarChar, 20),
                    Parametro("@Nuevo", nuevo.ToString()),
                    Parametro("@Comentario", comentario ?? "", SqlDbType.NVarChar, -1)
                });
            SellarAlta(TablaHistorial, id);
            return id;
        });

        public Siniestro ObtenerPorId(int id)
        {
            var t = Leer("SELECT " + ColumnasSelect + From + " WHERE s.Id = @Id", new[] { Parametro("@Id", id) });
            return t.Rows.Count == 0 ? null : Mapear(t.Rows[0]);
        }

        public List<Siniestro> Listar(FiltroSiniestro f)
        {
            var p = new List<SqlParameter> { Parametro("@Max", Math.Max(1, f.Maximo)) };
            var w = new StringBuilder(" WHERE 1 = 1");
            if (f.Estado.HasValue) { w.Append(" AND s.Estado = @Estado"); p.Add(Parametro("@Estado", f.Estado.Value.ToString())); }
            if (f.Tipo.HasValue) { w.Append(" AND s.Tipo = @Tipo"); p.Add(Parametro("@Tipo", f.Tipo.Value.ToString())); }
            if (f.Desde.HasValue) { w.Append(" AND s.FechaOcurrencia >= @Desde"); p.Add(Parametro("@Desde", f.Desde.Value.Date)); }
            if (f.Hasta.HasValue) { w.Append(" AND s.FechaOcurrencia <= @Hasta"); p.Add(Parametro("@Hasta", f.Hasta.Value.Date)); }
            if (f.ClienteId.HasValue) { w.Append(" AND s.ClienteId = @Cliente"); p.Add(Parametro("@Cliente", f.ClienteId.Value)); }
            if (f.PolizaId.HasValue) { w.Append(" AND s.PolizaId = @Poliza"); p.Add(Parametro("@Poliza", f.PolizaId.Value)); }
            var t = Leer("SELECT TOP (@Max) " + ColumnasSelect + From + w + " ORDER BY s.FechaDenuncia DESC, s.Id DESC", p);
            var lista = new List<Siniestro>();
            foreach (DataRow r in t.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public List<SiniestroHistorial> Historial(int siniestroId)
        {
            var t = Leer(@"
                SELECT h.Id, h.SiniestroId, h.Fecha, h.UsuarioId, u.NombreUsuario, h.EstadoAnterior, h.EstadoNuevo, "
                + ColumnaDescifrada("h.Comentario") + @"
                FROM SiniestroHistorial h LEFT JOIN Usuario u ON u.Id = h.UsuarioId
                WHERE h.SiniestroId = @Id ORDER BY h.Id",
                new[] { Parametro("@Id", siniestroId) });
            var lista = new List<SiniestroHistorial>();
            foreach (DataRow r in t.Rows)
                lista.Add(new SiniestroHistorial
                {
                    Id = (int)r["Id"],
                    SiniestroId = (int)r["SiniestroId"],
                    Fecha = (DateTime)r["Fecha"],
                    UsuarioId = r["UsuarioId"] as int?,
                    NombreUsuario = r["NombreUsuario"] as string,
                    EstadoAnterior = r["EstadoAnterior"] == DBNull.Value ? (EstadoSiniestro?)null : Estado(r["EstadoAnterior"]),
                    EstadoNuevo = Estado(r["EstadoNuevo"]),
                    Comentario = r["Comentario"] as string
                });
            return lista;
        }

        // Aprobados o pagados ocurridos desde "desde", de un cliente.
        public int ContarQueCuentan(int clienteId, DateTime desde) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM Siniestro WHERE ClienteId = @C AND Estado IN " + EstadosQueCuentan + " AND FechaOcurrencia >= @D",
            new[] { Parametro("@C", clienteId), Parametro("@D", desde.Date, SqlDbType.Date) }));

        // Lo mismo para todos los clientes (los que no tienen ninguno no figuran).
        public Dictionary<int, int> ContarQueCuentanPorCliente(DateTime desde)
        {
            var t = Leer("SELECT ClienteId, COUNT(*) AS N FROM Siniestro WHERE Estado IN " + EstadosQueCuentan
                         + " AND FechaOcurrencia >= @D GROUP BY ClienteId",
                new[] { Parametro("@D", desde.Date, SqlDbType.Date) });
            var res = new Dictionary<int, int>();
            foreach (DataRow r in t.Rows) res[(int)r["ClienteId"]] = Convert.ToInt32(r["N"]);
            return res;
        }

        private static SqlParameter Monto(string nombre, decimal? valor) =>
            new SqlParameter(nombre, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = (object)valor ?? DBNull.Value };

        private static EstadoSiniestro Estado(object v) => (EstadoSiniestro)Enum.Parse(typeof(EstadoSiniestro), (string)v);

        private static Siniestro Mapear(DataRow r) => new Siniestro
        {
            Id = (int)r["Id"],
            Numero = (string)r["Numero"],
            ClienteId = (int)r["ClienteId"],
            NombreCliente = r["NombreCliente"] as string,
            PolizaId = r["PolizaId"] as int?,
            NumeroPoliza = r["NumeroPoliza"] as string,
            VehiculoId = r["VehiculoId"] as int?,
            PatenteVehiculo = r["Patente"] as string,
            FechaOcurrencia = (DateTime)r["FechaOcurrencia"],
            FechaDenuncia = (DateTime)r["FechaDenuncia"],
            Tipo = (TipoSiniestro)Enum.Parse(typeof(TipoSiniestro), (string)r["Tipo"]),
            Descripcion = r["Descripcion"] as string,
            MontoEstimado = r["MontoEstimado"] as decimal?,
            MontoAprobado = r["MontoAprobado"] as decimal?,
            Estado = Estado(r["Estado"]),
            EsHistorico = (bool)r["EsHistorico"]
        };
    }
}
