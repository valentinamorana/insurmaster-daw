using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Poliza : BaseDAL
    {
        private const string TablaVehiculos = "PolizaVehiculo";

        private static readonly string Cols = @"
            Id, NumeroPoliza, CotizacionId, ClienteId, ProductoId, TipoCoberturaId,
            FechaInicio, FechaFin, Prima, Estado, FormaPago, EstadoPago,
            FechaActivacion, FechaSuspension, FechaCancelacion, " + ColumnaDescifrada("MotivoCancelacion") + @",
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        // incluirInactivas: tambien las dadas de baja (Activo = 0). Lo usa la migracion
        // del formato del DVH, que tiene que re-sellar todas las filas que entran al DVV.
        public List<Poliza> Listar(bool incluirRelaciones = true, bool incluirInactivas = false)
        {
            var sql = "SELECT " + Cols + " FROM Poliza" + (incluirInactivas ? "" : " WHERE Activo = 1") + " ORDER BY FechaInicio DESC";
            var tabla = Leer(sql);
            var lista = new List<Poliza>();
            foreach (DataRow r in tabla.Rows)
            {
                var p = Mapear(r);
                if (incluirRelaciones) CargarRelaciones(p);
                lista.Add(p);
            }
            return lista;
        }

        public Poliza ObtenerPorId(int id, bool incluirRelaciones = true)
        {
            var sql = "SELECT " + Cols + " FROM Poliza WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            if (tabla.Rows.Count == 0) return null;
            var p = Mapear(tabla.Rows[0]);
            if (incluirRelaciones) CargarRelaciones(p);
            return p;
        }

        public int Alta(Poliza p)
        {
            IniciarTransaccion();
            try
            {
                p.NumeroPoliza = SiguienteNumero("Poliza", "NumeroPoliza", "POL");
                var sql = @"
                    INSERT INTO Poliza
                        (NumeroPoliza, CotizacionId, ClienteId, ProductoId, TipoCoberturaId,
                         FechaInicio, FechaFin, Prima, Estado, FormaPago, EstadoPago,
                         FechaCreacion, CreadoPor, Activo, DVH)
                    OUTPUT INSERTED.Id
                    VALUES (@Num, @Cot, @Cli, @Prod, @TC, @FI, @FF, @Prima, @Est, @FP, @EP, @FC, @CP, 1, @DVH)";
                var id = (int)EscribirEscalar(sql, new[]
                {
                    Parametro("@Num", p.NumeroPoliza),
                    Parametro("@Cot", p.CotizacionId),
                    Parametro("@Cli", p.ClienteId),
                    Parametro("@Prod", p.ProductoId),
                    Parametro("@TC", p.TipoCoberturaId),
                    Parametro("@FI", p.FechaInicio),
                    Parametro("@FF", p.FechaFin),
                    Parametro("@Prima", p.Prima),
                    Parametro("@Est", (int)p.Estado),
                    Parametro("@FP", p.FormaPago),
                    Parametro("@EP", p.EstadoPago),
                    Parametro("@FC", p.FechaCreacion),
                    Parametro("@CP", (object)p.CreadoPor ?? DBNull.Value),
                    Parametro("@DVH", (object)p.DVH ?? DBNull.Value)
                });
                p.Id = id;

                foreach (var pv in p.Vehiculos)
                {
                    pv.PolizaId = id;
                    InsertarVehiculo(pv);
                }

                Confirmar();
                return id;
            }
            catch
            {
                Deshacer();
                throw;
            }
        }

        public void Actualizar(Poliza p)
        {
            var sql = @"
                UPDATE Poliza SET
                    Estado = @Est, FechaFin = @FF, Prima = @Prima,
                    TipoCoberturaId = @TC, FormaPago = @FP, EstadoPago = @EP,
                    FechaActivacion = @FA, FechaSuspension = @FS, FechaCancelacion = @FCAN,
                    MotivoCancelacion = " + Cifrar("@MC") + @",
                    DVH = @DVH,
                    FechaModificacion = @FM, ModificadoPor = @MP
                WHERE Id = @Id";
            Escribir(sql, new[]
            {
                Parametro("@Est", (int)p.Estado),
                Parametro("@FF", p.FechaFin),
                Parametro("@Prima", p.Prima),
                Parametro("@TC", p.TipoCoberturaId),
                Parametro("@FP", p.FormaPago),
                Parametro("@EP", p.EstadoPago),
                Parametro("@FA", (object)p.FechaActivacion ?? DBNull.Value),
                Parametro("@FS", (object)p.FechaSuspension ?? DBNull.Value),
                Parametro("@FCAN", (object)p.FechaCancelacion ?? DBNull.Value),
                Parametro("@MC", (object)p.MotivoCancelacion ?? DBNull.Value),
                Parametro("@DVH", (object)p.DVH ?? DBNull.Value),
                Parametro("@FM", DateTime.Now),
                Parametro("@MP", (object)p.ModificadoPor ?? DBNull.Value),
                Parametro("@Id", p.Id)
            });
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Poliza SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        public List<string> ListarDVH()
        {
            var tabla = Leer("SELECT ISNULL(DVH, '') AS DVH FROM Poliza ORDER BY Id");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        public void InsertarVehiculo(PolizaVehiculo pv) => EscribirSellado(TablaVehiculos, () =>
        {
            var sql = @"
                INSERT INTO PolizaVehiculo (PolizaId, VehiculoId, PrimaVehiculo, FechaBaja, MotivoBaja)
                OUTPUT INSERTED.Id
                VALUES (@P, @V, @Prima, @FB, " + Cifrar("@MB") + ")";
            pv.Id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@P", pv.PolizaId),
                Parametro("@V", pv.VehiculoId),
                Parametro("@Prima", pv.PrimaVehiculo),
                Parametro("@FB", (object)pv.FechaBaja ?? DBNull.Value),
                Parametro("@MB", (object)pv.MotivoBaja ?? DBNull.Value)
            });
            SellarAlta(TablaVehiculos, pv.Id);
        });

        public void DarBajaVehiculo(int polizaVehiculoId, string motivo) => EscribirSellado(TablaVehiculos, () =>
        {
            Escribir(@"UPDATE PolizaVehiculo SET FechaBaja = @F, MotivoBaja = " + Cifrar("@M") + " WHERE Id = @Id",
                new[]
                {
                    Parametro("@F", DateTime.Now),
                    Parametro("@M", (object)motivo ?? DBNull.Value),
                    Parametro("@Id", polizaVehiculoId)
                });
            SellarFila(TablaVehiculos, polizaVehiculoId);
        });

        public void RestaurarVehiculo(int polizaVehiculoId) => EscribirSellado(TablaVehiculos, () =>
        {
            Escribir(@"UPDATE PolizaVehiculo SET FechaBaja = NULL, MotivoBaja = NULL WHERE Id = @Id",
                new[] { Parametro("@Id", polizaVehiculoId) });
            SellarFila(TablaVehiculos, polizaVehiculoId);
        });

        // Deja una fila de la flota exactamente como estaba antes de un endoso (lo usa
        // el deshacer de los comandos): baja, motivo y prima. Reactivar/Escalar no
        // sirven para eso, porque la baja vuelve con fecha nueva y escalar redondea.
        public void RestaurarFilaVehiculo(int polizaVehiculoId, DateTime? fechaBaja, string motivoBaja, decimal primaVehiculo) =>
            EscribirSellado(TablaVehiculos, () =>
            {
                Escribir(@"UPDATE PolizaVehiculo SET FechaBaja = @F, MotivoBaja = " + Cifrar("@M") + ", PrimaVehiculo = @Prima WHERE Id = @Id",
                    new[]
                    {
                        Parametro("@F", (object)fechaBaja ?? DBNull.Value),
                        Parametro("@M", (object)motivoBaja ?? DBNull.Value),
                        Parametro("@Prima", primaVehiculo),
                        Parametro("@Id", polizaVehiculoId)
                    });
                SellarFila(TablaVehiculos, polizaVehiculoId);
            });

        // Re-alta de un vehiculo que ya estuvo en la flota: reactiva la fila historica
        // (en vez de insertar una nueva, que chocaria contra UQ_PolizaVehiculo) y le fija
        // la prima del nuevo endoso.
        public void ReactivarVehiculo(int polizaVehiculoId, decimal primaVehiculo) => EscribirSellado(TablaVehiculos, () =>
        {
            Escribir(@"UPDATE PolizaVehiculo SET FechaBaja = NULL, MotivoBaja = NULL, PrimaVehiculo = @Prima WHERE Id = @Id",
                new[]
                {
                    Parametro("@Prima", primaVehiculo),
                    Parametro("@Id", polizaVehiculoId)
                });
            SellarFila(TablaVehiculos, polizaVehiculoId);
        });

        // Numero de una poliza en curso (Vigente/Renovada/Suspendida y sin vencer), distinta de la
        // excluida, donde el vehiculo ya esta activo (sin baja). NULL si no esta asegurado en ninguna otra.
        // Sirve para impedir doble cobertura del mismo vehiculo. La suspendida cuenta: se puede
        // reactivar, y si mientras tanto el vehiculo entro en otra poliza quedaba asegurado dos veces.
        public string PolizaVigenteConVehiculo(int vehiculoId, int excluirPolizaId = 0)
        {
            var sql = @"
                SELECT TOP 1 p.NumeroPoliza
                FROM PolizaVehiculo pv
                INNER JOIN Poliza p ON p.Id = pv.PolizaId
                WHERE pv.VehiculoId = @V
                  AND pv.FechaBaja IS NULL
                  AND p.Activo = 1
                  AND p.Estado IN (@Vig, @Ren, @Sus)
                  AND p.FechaFin >= @Hoy
                  AND p.Id <> @Excl";
            var tabla = Leer(sql, new[]
            {
                Parametro("@V", vehiculoId),
                Parametro("@Vig", (int)EstadoPoliza.Vigente),
                Parametro("@Ren", (int)EstadoPoliza.Renovada),
                Parametro("@Sus", (int)EstadoPoliza.Suspendida),
                Parametro("@Hoy", DateTime.Today),
                Parametro("@Excl", excluirPolizaId)
            });
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0]["NumeroPoliza"].ToString();
        }

        // Numero de una poliza en curso del cliente (mismo criterio), o NULL. El cliente
        // no se puede dar de baja mientras tenga una: la poliza quedaria sin titular.
        public string PolizaEnCursoDeCliente(int clienteId)
        {
            var sql = @"
                SELECT TOP 1 NumeroPoliza
                FROM Poliza
                WHERE ClienteId = @C
                  AND Activo = 1
                  AND Estado IN (@Vig, @Ren, @Sus)
                  AND FechaFin >= @Hoy";
            var tabla = Leer(sql, new[]
            {
                Parametro("@C", clienteId),
                Parametro("@Vig", (int)EstadoPoliza.Vigente),
                Parametro("@Ren", (int)EstadoPoliza.Renovada),
                Parametro("@Sus", (int)EstadoPoliza.Suspendida),
                Parametro("@Hoy", DateTime.Today)
            });
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0]["NumeroPoliza"].ToString();
        }

        // Numero de una poliza en curso (mismo criterio) que usa el producto o el tipo de
        // cobertura, o NULL: no se dan de baja mientras una poliza los use.
        public string PolizaEnCursoConProducto(int productoId) => PolizaEnCursoPor("ProductoId", productoId);

        public string PolizaEnCursoConCobertura(int tipoCoberturaId) => PolizaEnCursoPor("TipoCoberturaId", tipoCoberturaId);

        // columna viene solo de los dos metodos de arriba (constantes), nunca del usuario.
        private string PolizaEnCursoPor(string columna, int id)
        {
            var sql = @"
                SELECT TOP 1 NumeroPoliza
                FROM Poliza
                WHERE " + columna + @" = @Id
                  AND Activo = 1
                  AND Estado IN (@Vig, @Ren, @Sus)
                  AND FechaFin >= @Hoy";
            var tabla = Leer(sql, new[]
            {
                Parametro("@Id", id),
                Parametro("@Vig", (int)EstadoPoliza.Vigente),
                Parametro("@Ren", (int)EstadoPoliza.Renovada),
                Parametro("@Sus", (int)EstadoPoliza.Suspendida),
                Parametro("@Hoy", DateTime.Today)
            });
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0]["NumeroPoliza"].ToString();
        }

        // ---- Migracion: una cotizacion se emite una sola vez ----
        // Indice unico filtrado sobre Poliza(CotizacionId) (en el DDL consolidado ya
        // viene; una base anterior lo recibe al arrancar, como DAL_Configuracion).
        // Es el respaldo en la base del control de BO_Poliza.Emitir.
        // Devuelve: 0 si lo creo ahora, -1 si ya existia, o la cantidad de cotizaciones
        // con mas de una poliza activa: en ese caso NO lo crea (fallaria) y el arranque
        // sigue; las duplicadas se tienen que resolver a mano (anular una) para que el
        // proximo arranque lo cree.
        public const string IndiceCotizacionUnica = "UX_Poliza_Cotizacion";

        public int AsegurarIndiceCotizacionUnica()
        {
            var r = EscribirEscalar(@"
                IF EXISTS (SELECT 1 FROM sys.indexes
                           WHERE name = '" + IndiceCotizacionUnica + @"' AND object_id = OBJECT_ID('dbo.Poliza'))
                BEGIN SELECT -1; RETURN; END;
                DECLARE @dup INT = (SELECT COUNT(*) FROM (
                    SELECT CotizacionId FROM dbo.Poliza WHERE Activo = 1
                    GROUP BY CotizacionId HAVING COUNT(*) > 1) d);
                IF @dup > 0 BEGIN SELECT @dup; RETURN; END;
                CREATE UNIQUE INDEX " + IndiceCotizacionUnica + @" ON dbo.Poliza(CotizacionId) WHERE Activo = 1;
                SELECT 0;");
            return r == null || r == DBNull.Value ? 0 : Convert.ToInt32(r);
        }

        // CHECKs de Poliza y Cotizacion (A-08, A-19): los mismos del DDL y del script 017.
        // Se crean al arrancar y despues de un restore si faltan (una base a la que no se
        // le corrio el 017, o un backup anterior). Si hay filas que no cumplen uno, ese no
        // se crea y se devuelve su nombre: el arranque sigue y se avisa.
        public static readonly IReadOnlyList<string[]> Checks = new[]
        {
            new[] { "Cotizacion", "CK_Cotizacion_Estado", "Estado BETWEEN 1 AND 4" },
            new[] { "Cotizacion", "CK_Cotizacion_VigenciaMeses", "VigenciaMeses > 0" },
            new[] { "Cotizacion", "CK_Cotizacion_Montos", "PrimaBase >= 0 AND MontoDescuentos >= 0 AND PrimaFinal >= 0 AND FactorClienteTotal > 0" },
            new[] { "Poliza", "CK_Poliza_Estado", "Estado BETWEEN 1 AND 6" },
            new[] { "Poliza", "CK_Poliza_FormaPago", "FormaPago IN (N'CONTADO', N'MENSUAL', N'TRIMESTRAL', N'SEMESTRAL', N'ANUAL')" },
            new[] { "Poliza", "CK_Poliza_EstadoPago", "EstadoPago IN (N'PENDIENTE', N'AL_DIA', N'EN_MORA', N'PAGADA')" },
            new[] { "Poliza", "CK_Poliza_Prima", "Prima >= 0" },
            new[] { "Poliza", "CK_Poliza_Fechas", "FechaFin >= FechaInicio" }
        };

        // Devuelve los CHECKs creados y, aparte, los que no se pudieron crear.
        public List<string> AsegurarChecks(out List<string> rechazados)
        {
            var creados = new List<string>();
            rechazados = new List<string>();
            foreach (var c in Checks)
            {
                // NOT (condicion) no elige filas con NULL, igual que el CHECK las acepta.
                var r = Convert.ToInt32(EscribirEscalar(
                    "IF OBJECT_ID(N'dbo." + c[1] + "', 'C') IS NOT NULL BEGIN SELECT 0; RETURN; END; " +
                    "IF EXISTS (SELECT 1 FROM dbo." + c[0] + " WHERE NOT (" + c[2] + ")) BEGIN SELECT -1; RETURN; END; " +
                    "ALTER TABLE dbo." + c[0] + " ADD CONSTRAINT " + c[1] + " CHECK (" + c[2] + "); SELECT 1;"));
                if (r == 1) creados.Add(c[1]);
                else if (r < 0) rechazados.Add(c[1]);
            }
            return creados;
        }

        // Historial del cliente para las reglas de descuento (PROMO_BIENVENIDA, FIDELIDAD):
        //  - emitidas: todas sus polizas menos las anuladas (una anulada nunca tuvo efecto);
        //  - cumplidas: las que cumplieron o estan cumpliendo su vigencia (vigente,
        //    renovada o vencida); no cuentan canceladas, suspendidas ni anuladas.
        public void ContarPolizasDeCliente(int clienteId, out int emitidas, out int cumplidas)
        {
            var tabla = Leer(@"
                SELECT COUNT(CASE WHEN Estado <> @Anu THEN 1 END) AS Emitidas,
                       COUNT(CASE WHEN Estado IN (@Vig, @Ren, @Ven) THEN 1 END) AS Cumplidas
                FROM Poliza
                WHERE ClienteId = @C AND Activo = 1",
                new[]
                {
                    Parametro("@C", clienteId),
                    Parametro("@Anu", (int)EstadoPoliza.Anulada),
                    Parametro("@Vig", (int)EstadoPoliza.Vigente),
                    Parametro("@Ren", (int)EstadoPoliza.Renovada),
                    Parametro("@Ven", (int)EstadoPoliza.Vencida)
                });
            emitidas = Convert.ToInt32(tabla.Rows[0]["Emitidas"]);
            cumplidas = Convert.ToInt32(tabla.Rows[0]["Cumplidas"]);
        }

        // La prima de cada vehiculo activo acompana al cambio de cobertura de la poliza
        // (se multiplica por el mismo factor), asi la suma de la flota sigue cerrando
        // contra la prima total y una baja posterior resta el valor correcto.
        public void EscalarPrimasVehiculos(int polizaId, decimal factor) => EscribirSellado(TablaVehiculos, () =>
        {
            Escribir("UPDATE PolizaVehiculo SET PrimaVehiculo = ROUND(PrimaVehiculo * @F, 2) WHERE PolizaId = @P AND FechaBaja IS NULL",
                new[] { Parametro("@F", factor), Parametro("@P", polizaId) });
            Sellar(TablaVehiculos, "PolizaId = @PSellar AND FechaBaja IS NULL", Parametro("@PSellar", polizaId));
        });

        private void CargarRelaciones(Poliza p)
        {
            p.Cliente = new DAL_Cliente().ObtenerPorId(p.ClienteId);
            p.Producto = new DAL_Producto().ObtenerPorId(p.ProductoId);
            p.TipoCobertura = new DAL_TipoCobertura().ObtenerPorId(p.TipoCoberturaId);
            p.Vehiculos = LeerVehiculos(p.Id);
        }

        private List<PolizaVehiculo> LeerVehiculos(int polizaId)
        {
            var sql = @"
                SELECT pv.Id, pv.PolizaId, pv.VehiculoId, pv.PrimaVehiculo, pv.FechaBaja, " + ColumnaDescifrada("pv.MotivoBaja") + @",
                       v.Id AS V_Id, v.ClienteId, v.Patente, v.Marca, v.Modelo, v.AnioFabricacion,
                       " + ColumnaDescifrada("v.NumeroMotor") + ", " + ColumnaDescifrada("v.NumeroChasis") + @", v.TipoVehiculo, v.ValorMercado, v.ValorAsegurado,
                       v.Validado, v.FechaCreacion, v.FechaModificacion, v.CreadoPor, v.ModificadoPor, v.Activo
                FROM PolizaVehiculo pv
                INNER JOIN Vehiculo v ON v.Id = pv.VehiculoId
                WHERE pv.PolizaId = @P";
            var tabla = Leer(sql, new[] { Parametro("@P", polizaId) });
            var lista = new List<PolizaVehiculo>();
            foreach (DataRow r in tabla.Rows)
            {
                var pv = new PolizaVehiculo
                {
                    Id = Convert.ToInt32(r["Id"]),
                    PolizaId = Convert.ToInt32(r["PolizaId"]),
                    VehiculoId = Convert.ToInt32(r["VehiculoId"]),
                    PrimaVehiculo = Convert.ToDecimal(r["PrimaVehiculo"]),
                    FechaBaja = r["FechaBaja"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaBaja"]),
                    MotivoBaja = r["MotivoBaja"] == DBNull.Value ? null : r["MotivoBaja"].ToString(),
                };
                var vehRow = AFilaVehiculo(r);
                pv.Vehiculo = DAL_Vehiculo.Mapear(vehRow);
                lista.Add(pv);
            }
            return lista;
        }

        private static DataRow AFilaVehiculo(DataRow joined)
        {
            var t = new DataTable();
            t.Columns.Add("Id"); t.Columns.Add("ClienteId"); t.Columns.Add("Patente");
            t.Columns.Add("Marca"); t.Columns.Add("Modelo"); t.Columns.Add("AnioFabricacion");
            t.Columns.Add("NumeroMotor"); t.Columns.Add("NumeroChasis"); t.Columns.Add("TipoVehiculo");
            t.Columns.Add("ValorMercado"); t.Columns.Add("ValorAsegurado"); t.Columns.Add("Validado");
            t.Columns.Add("FechaCreacion"); t.Columns.Add("FechaModificacion");
            t.Columns.Add("CreadoPor"); t.Columns.Add("ModificadoPor"); t.Columns.Add("Activo");
            var nr = t.NewRow();
            nr["Id"] = joined["V_Id"];
            nr["ClienteId"] = joined["ClienteId"];
            nr["Patente"] = joined["Patente"];
            nr["Marca"] = joined["Marca"];
            nr["Modelo"] = joined["Modelo"];
            nr["AnioFabricacion"] = joined["AnioFabricacion"];
            nr["NumeroMotor"] = joined["NumeroMotor"];
            nr["NumeroChasis"] = joined["NumeroChasis"];
            nr["TipoVehiculo"] = joined["TipoVehiculo"];
            nr["ValorMercado"] = joined["ValorMercado"];
            nr["ValorAsegurado"] = joined["ValorAsegurado"];
            nr["Validado"] = joined["Validado"];
            nr["FechaCreacion"] = joined["FechaCreacion"];
            nr["FechaModificacion"] = joined["FechaModificacion"];
            nr["CreadoPor"] = joined["CreadoPor"];
            nr["ModificadoPor"] = joined["ModificadoPor"];
            nr["Activo"] = joined["Activo"];
            return nr;
        }

        internal static Poliza Mapear(DataRow r)
        {
            return new Poliza
            {
                Id = Convert.ToInt32(r["Id"]),
                NumeroPoliza = r["NumeroPoliza"].ToString(),
                CotizacionId = Convert.ToInt32(r["CotizacionId"]),
                ClienteId = Convert.ToInt32(r["ClienteId"]),
                ProductoId = Convert.ToInt32(r["ProductoId"]),
                TipoCoberturaId = Convert.ToInt32(r["TipoCoberturaId"]),
                FechaInicio = Convert.ToDateTime(r["FechaInicio"]),
                FechaFin = Convert.ToDateTime(r["FechaFin"]),
                Prima = Convert.ToDecimal(r["Prima"]),
                Estado = (EstadoPoliza)Convert.ToInt32(r["Estado"]),
                FormaPago = r["FormaPago"].ToString(),
                EstadoPago = r["EstadoPago"].ToString(),
                FechaActivacion = r["FechaActivacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaActivacion"]),
                FechaSuspension = r["FechaSuspension"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaSuspension"]),
                FechaCancelacion = r["FechaCancelacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaCancelacion"]),
                MotivoCancelacion = r["MotivoCancelacion"] == DBNull.Value ? null : r["MotivoCancelacion"].ToString(),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                FechaModificacion = r["FechaModificacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaModificacion"]),
                CreadoPor = r["CreadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CreadoPor"]),
                ModificadoPor = r["ModificadoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ModificadoPor"]),
                Activo = Convert.ToBoolean(r["Activo"]),
                DVH = r["DVH"] == DBNull.Value ? null : r["DVH"].ToString()
            };
        }
    }
}
