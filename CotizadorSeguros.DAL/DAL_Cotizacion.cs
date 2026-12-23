using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_Cotizacion : BaseDAL
    {
        private const string Cols = @"
            Id, NumeroCotizacion, Fecha, ClienteId, ProductoId, TipoCoberturaId,
            VigenciaMeses, VigenteHasta, PrimaBase, FactorClienteTotal, MontoDescuentos, PrimaFinal, Estado,
            FechaCreacion, FechaModificacion, CreadoPor, ModificadoPor, Activo, DVH";

        public List<Cotizacion> Listar(bool incluirRelaciones = true)
        {
            var sql = "SELECT " + Cols + " FROM Cotizacion WHERE Activo = 1 ORDER BY Fecha DESC";
            var tabla = Leer(sql);
            var lista = new List<Cotizacion>();
            foreach (DataRow r in tabla.Rows)
            {
                var c = Mapear(r);
                if (incluirRelaciones) CargarRelaciones(c);
                lista.Add(c);
            }
            return lista;
        }

        public List<Cotizacion> ListarPorCliente(int clienteId, bool incluirRelaciones = true)
        {
            var sql = "SELECT " + Cols + " FROM Cotizacion WHERE ClienteId = @C AND Activo = 1 ORDER BY Fecha DESC";
            var tabla = Leer(sql, new[] { Parametro("@C", clienteId) });
            var lista = new List<Cotizacion>();
            foreach (DataRow r in tabla.Rows)
            {
                var c = Mapear(r);
                if (incluirRelaciones) CargarRelaciones(c);
                lista.Add(c);
            }
            return lista;
        }

        public Cotizacion ObtenerPorId(int id, bool incluirRelaciones = true)
        {
            var sql = "SELECT " + Cols + " FROM Cotizacion WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            if (tabla.Rows.Count == 0) return null;
            var c = Mapear(tabla.Rows[0]);
            if (incluirRelaciones) CargarRelaciones(c);
            return c;
        }

        public int Alta(Cotizacion cot)
        {
            IniciarTransaccion();
            try
            {
                cot.NumeroCotizacion = SiguienteNumero("Cotizacion", "NumeroCotizacion", "COT");
                var sql = @"
                    INSERT INTO Cotizacion
                        (NumeroCotizacion, Fecha, ClienteId, ProductoId, TipoCoberturaId,
                         VigenciaMeses, VigenteHasta, PrimaBase, FactorClienteTotal, MontoDescuentos,
                         PrimaFinal, Estado, FechaCreacion, CreadoPor, Activo, DVH)
                    OUTPUT INSERTED.Id
                    VALUES (@Num, @Fecha, @Cli, @Prod, @TC, @VigM, @VigHasta, @PB, @FCT, @MD, @PF, @Est, @FC, @CP, 1, @DVH)";
                var id = (int)EscribirEscalar(sql, new[]
                {
                    Parametro("@Num", cot.NumeroCotizacion),
                    Parametro("@Fecha", cot.Fecha),
                    Parametro("@Cli", cot.ClienteId),
                    Parametro("@Prod", cot.ProductoId),
                    Parametro("@TC", cot.TipoCoberturaId),
                    Parametro("@VigM", cot.VigenciaMeses),
                    Parametro("@VigHasta", cot.VigenteHasta),
                    Parametro("@PB", cot.PrimaBase),
                    Parametro("@FCT", cot.FactorClienteTotal),
                    Parametro("@MD", cot.MontoDescuentos),
                    Parametro("@PF", cot.PrimaFinal),
                    Parametro("@Est", (int)cot.Estado),
                    Parametro("@FC", cot.FechaCreacion),
                    Parametro("@CP", (object)cot.CreadoPor ?? DBNull.Value),
                    Parametro("@DVH", (object)cot.DVH ?? DBNull.Value)
                });
                cot.Id = id;

                // Vehiculos (flota)
                foreach (var cv in cot.Vehiculos)
                {
                    cv.CotizacionId = id;
                    InsertarVehiculo(cv);
                }

                // Factor cliente
                if (cot.FactoresCliente != null)
                {
                    cot.FactoresCliente.CotizacionId = id;
                    InsertarFactorCliente(cot.FactoresCliente);
                }

                // Descuentos aplicados
                foreach (var cd in cot.Descuentos)
                {
                    cd.CotizacionId = id;
                    InsertarDescuento(cd);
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

        public void ActualizarEstado(int id, EstadoCotizacion estado, int? usuario)
        {
            Escribir(@"UPDATE Cotizacion SET Estado = @E, FechaModificacion = @F, ModificadoPor = @U WHERE Id = @Id",
                new[]
                {
                    Parametro("@E", (int)estado),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value),
                    Parametro("@Id", id)
                });
        }

        // Pasa la cotizacion a Convertida SOLO si sigue Activa y vigente, en una sola sentencia.
        // Devuelve false si no estaba Activa o ya vencio (otra emision la convirtio primero). Es el
        // candado de la emision: con doble clic, dos requests leian la cotizacion
        // Activa, pasaban la validacion y emitian dos polizas. El UPDATE toma el lock
        // de la fila; el segundo espera, y al seguir ya no la encuentra Activa.
        public bool ConvertirSiActiva(int id, int? usuario)
        {
            var filas = Escribir(@"
                UPDATE Cotizacion SET Estado = @Conv, FechaModificacion = @F, ModificadoPor = @U
                WHERE Id = @Id AND Estado = @Act AND VigenteHasta >= @Hoy",
                new[]
                {
                    Parametro("@Conv", (int)EstadoCotizacion.Convertida),
                    Parametro("@Act", (int)EstadoCotizacion.Activa),
                    Parametro("@F", DateTime.Now),
                    Parametro("@U", (object)usuario ?? DBNull.Value),
                    Parametro("@Hoy", DateTime.Today),
                    Parametro("@Id", id)
                });
            return filas == 1;
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE Cotizacion SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", (object)dvh ?? DBNull.Value), Parametro("@Id", id) });
        }

        public List<string> ListarDVH()
        {
            var tabla = Leer("SELECT ISNULL(DVH, '') AS DVH FROM Cotizacion ORDER BY Id");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        private void InsertarVehiculo(CotizacionVehiculo cv) => EscribirSellado("CotizacionVehiculo", () =>
        {
            var sql = @"
                INSERT INTO CotizacionVehiculo
                    (CotizacionId, VehiculoId, PrimaVehiculo, FactorAntiguedad, FactorTipoVehiculo, FactorZona, FactorVehiculoTotal)
                OUTPUT INSERTED.Id
                VALUES (@C, @V, @P, @A, @T, @Z, @TT)";
            cv.Id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@C", cv.CotizacionId),
                Parametro("@V", cv.VehiculoId),
                Parametro("@P", cv.PrimaVehiculo),
                Parametro("@A", cv.FactorAntiguedad),
                Parametro("@T", cv.FactorTipoVehiculo),
                Parametro("@Z", cv.FactorZona),
                Parametro("@TT", cv.FactorVehiculoTotal)
            });
            SellarAlta("CotizacionVehiculo", cv.Id);
        });

        private void InsertarFactorCliente(FactorRiesgoCliente f) => EscribirSellado("FactorRiesgoCliente", () =>
        {
            var sql = @"
                INSERT INTO FactorRiesgoCliente (CotizacionId, FactorEdad, FactorAntecedentes, FactorHistorial, FactorTotal)
                OUTPUT INSERTED.Id
                VALUES (@C, @E, @A, @H, @T)";
            f.Id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@C", f.CotizacionId),
                Parametro("@E", f.FactorEdad),
                Parametro("@A", f.FactorAntecedentes),
                Parametro("@H", f.FactorHistorial),
                Parametro("@T", f.FactorTotal)
            });
            SellarAlta("FactorRiesgoCliente", f.Id);
        });

        private void InsertarDescuento(CotizacionDescuento cd) => EscribirSellado("CotizacionDescuento", () =>
        {
            var sql = @"
                INSERT INTO CotizacionDescuento (CotizacionId, DescuentoId, MontoAplicado)
                OUTPUT INSERTED.Id VALUES (@C, @D, @M)";
            cd.Id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@C", cd.CotizacionId),
                Parametro("@D", cd.DescuentoId),
                Parametro("@M", cd.MontoAplicado)
            });
            SellarAlta("CotizacionDescuento", cd.Id);
        });

        private void CargarRelaciones(Cotizacion cot)
        {
            // Cliente, Producto, TipoCobertura
            var dC = new DAL_Cliente(); cot.Cliente = dC.ObtenerPorId(cot.ClienteId);
            var dP = new DAL_Producto(); cot.Producto = dP.ObtenerPorId(cot.ProductoId);
            var dT = new DAL_TipoCobertura(); cot.TipoCobertura = dT.ObtenerPorId(cot.TipoCoberturaId);

            // Vehiculos
            cot.Vehiculos = LeerVehiculos(cot.Id);

            // Descuentos
            cot.Descuentos = LeerDescuentos(cot.Id);

            // FactorCliente
            cot.FactoresCliente = LeerFactorCliente(cot.Id);
        }

        private List<CotizacionVehiculo> LeerVehiculos(int cotizacionId)
        {
            var sql = @"
                SELECT cv.Id, cv.CotizacionId, cv.VehiculoId, cv.PrimaVehiculo,
                       cv.FactorAntiguedad, cv.FactorTipoVehiculo, cv.FactorZona, cv.FactorVehiculoTotal,
                       v.Id AS V_Id, v.ClienteId, v.Patente, v.Marca, v.Modelo, v.AnioFabricacion,
                       " + ColumnaDescifrada("v.NumeroMotor") + ", " + ColumnaDescifrada("v.NumeroChasis") + @",
                       v.TipoVehiculo, v.ValorMercado, v.ValorAsegurado,
                       v.Validado, v.FechaCreacion, v.FechaModificacion, v.CreadoPor, v.ModificadoPor, v.Activo
                FROM CotizacionVehiculo cv
                INNER JOIN Vehiculo v ON v.Id = cv.VehiculoId
                WHERE cv.CotizacionId = @C";
            var tabla = Leer(sql, new[] { Parametro("@C", cotizacionId) });
            var lista = new List<CotizacionVehiculo>();
            foreach (DataRow r in tabla.Rows)
            {
                var cv = new CotizacionVehiculo
                {
                    Id = Convert.ToInt32(r["Id"]),
                    CotizacionId = Convert.ToInt32(r["CotizacionId"]),
                    VehiculoId = Convert.ToInt32(r["VehiculoId"]),
                    PrimaVehiculo = Convert.ToDecimal(r["PrimaVehiculo"]),
                    FactorAntiguedad = Convert.ToDecimal(r["FactorAntiguedad"]),
                    FactorTipoVehiculo = Convert.ToDecimal(r["FactorTipoVehiculo"]),
                    FactorZona = Convert.ToDecimal(r["FactorZona"]),
                    FactorVehiculoTotal = Convert.ToDecimal(r["FactorVehiculoTotal"])
                };
                // Mapear vehiculo desde columnas v.*
                var vehRow = AFilaVehiculo(r);
                cv.Vehiculo = DAL_Vehiculo.Mapear(vehRow);
                lista.Add(cv);
            }
            return lista;
        }

        private List<CotizacionDescuento> LeerDescuentos(int cotizacionId)
        {
            var sql = @"
                SELECT cd.Id, cd.CotizacionId, cd.DescuentoId, cd.MontoAplicado,
                       d.Id AS D_Id, d.Codigo, d.Nombre, d.Tipo, d.Valor, d.ValorExtra, d.MontoMinimo,
                       d.FechaInicioVigencia, d.FechaFinVigencia, d.RequiereAprobacion, " + ColumnaDescifrada("d.Descripcion") + @",
                       d.FechaCreacion, d.FechaModificacion, d.CreadoPor, d.ModificadoPor, d.Activo
                FROM CotizacionDescuento cd
                INNER JOIN Descuento d ON d.Id = cd.DescuentoId
                WHERE cd.CotizacionId = @C";
            var tabla = Leer(sql, new[] { Parametro("@C", cotizacionId) });
            var lista = new List<CotizacionDescuento>();
            foreach (DataRow r in tabla.Rows)
            {
                var cd = new CotizacionDescuento
                {
                    Id = Convert.ToInt32(r["Id"]),
                    CotizacionId = Convert.ToInt32(r["CotizacionId"]),
                    DescuentoId = Convert.ToInt32(r["DescuentoId"]),
                    MontoAplicado = Convert.ToDecimal(r["MontoAplicado"]),
                    Descuento = DAL_Descuento.Mapear(ToDescuentoRow(r))
                };
                lista.Add(cd);
            }
            return lista;
        }

        private FactorRiesgoCliente LeerFactorCliente(int cotizacionId)
        {
            var sql = "SELECT Id, CotizacionId, FactorEdad, FactorAntecedentes, FactorHistorial, FactorTotal FROM FactorRiesgoCliente WHERE CotizacionId = @C";
            var tabla = Leer(sql, new[] { Parametro("@C", cotizacionId) });
            if (tabla.Rows.Count == 0) return null;
            var r = tabla.Rows[0];
            return new FactorRiesgoCliente
            {
                Id = Convert.ToInt32(r["Id"]),
                CotizacionId = Convert.ToInt32(r["CotizacionId"]),
                FactorEdad = Convert.ToDecimal(r["FactorEdad"]),
                FactorAntecedentes = Convert.ToDecimal(r["FactorAntecedentes"]),
                FactorHistorial = Convert.ToDecimal(r["FactorHistorial"]),
                FactorTotal = Convert.ToDecimal(r["FactorTotal"])
            };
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

        private static DataRow ToDescuentoRow(DataRow joined)
        {
            var t = new DataTable();
            t.Columns.Add("Id"); t.Columns.Add("Codigo"); t.Columns.Add("Nombre"); t.Columns.Add("Tipo");
            t.Columns.Add("Valor"); t.Columns.Add("ValorExtra"); t.Columns.Add("MontoMinimo");
            t.Columns.Add("FechaInicioVigencia"); t.Columns.Add("FechaFinVigencia");
            t.Columns.Add("RequiereAprobacion"); t.Columns.Add("Descripcion");
            t.Columns.Add("FechaCreacion"); t.Columns.Add("FechaModificacion");
            t.Columns.Add("CreadoPor"); t.Columns.Add("ModificadoPor"); t.Columns.Add("Activo");
            var nr = t.NewRow();
            nr["Id"] = joined["D_Id"];
            nr["Codigo"] = joined["Codigo"];
            nr["Nombre"] = joined["Nombre"];
            nr["Tipo"] = joined["Tipo"];
            nr["Valor"] = joined["Valor"];
            nr["ValorExtra"] = joined["ValorExtra"];
            nr["MontoMinimo"] = joined["MontoMinimo"];
            nr["FechaInicioVigencia"] = joined["FechaInicioVigencia"];
            nr["FechaFinVigencia"] = joined["FechaFinVigencia"];
            nr["RequiereAprobacion"] = joined["RequiereAprobacion"];
            nr["Descripcion"] = joined["Descripcion"];
            nr["FechaCreacion"] = joined["FechaCreacion"];
            nr["FechaModificacion"] = joined["FechaModificacion"];
            nr["CreadoPor"] = joined["CreadoPor"];
            nr["ModificadoPor"] = joined["ModificadoPor"];
            nr["Activo"] = joined["Activo"];
            return nr;
        }

        internal static Cotizacion Mapear(DataRow r)
        {
            return new Cotizacion
            {
                Id = Convert.ToInt32(r["Id"]),
                NumeroCotizacion = r["NumeroCotizacion"].ToString(),
                Fecha = Convert.ToDateTime(r["Fecha"]),
                ClienteId = Convert.ToInt32(r["ClienteId"]),
                ProductoId = Convert.ToInt32(r["ProductoId"]),
                TipoCoberturaId = Convert.ToInt32(r["TipoCoberturaId"]),
                VigenciaMeses = Convert.ToInt32(r["VigenciaMeses"]),
                VigenteHasta = Convert.ToDateTime(r["VigenteHasta"]),
                PrimaBase = Convert.ToDecimal(r["PrimaBase"]),
                FactorClienteTotal = Convert.ToDecimal(r["FactorClienteTotal"]),
                MontoDescuentos = Convert.ToDecimal(r["MontoDescuentos"]),
                PrimaFinal = Convert.ToDecimal(r["PrimaFinal"]),
                Estado = (EstadoCotizacion)Convert.ToInt32(r["Estado"]),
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
