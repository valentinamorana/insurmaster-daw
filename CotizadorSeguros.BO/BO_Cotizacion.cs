using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO.Builders;
using CotizadorSeguros.BO.Descuentos;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Cotizacion
    {
        private const decimal DescuentoMaximoPorcentaje = 70m;
        private const decimal PrimaMinimaPorVehiculo = 500m;
        private const decimal ValorReferenciaMercado = 2_000_000m;

        private readonly DAL_Cotizacion _dal = new DAL_Cotizacion();
        private readonly DAL_Cliente _dalCliente = new DAL_Cliente();
        private readonly DAL_Vehiculo _dalVehiculo = new DAL_Vehiculo();
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_Producto _dalProducto = new DAL_Producto();
        private readonly DAL_TipoCobertura _dalTC = new DAL_TipoCobertura();
        private readonly DAL_Descuento _dalDesc = new DAL_Descuento();
        private readonly DAL_FactorRiesgo _dalFactor = new DAL_FactorRiesgo();

        public List<Cotizacion> Listar() => _dal.Listar();
        public List<Cotizacion> ListarPorCliente(int clienteId) => _dal.ListarPorCliente(clienteId);
        public Cotizacion ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        public Cotizacion Cotizar(int clienteId, List<int> vehiculoIds, int productoId,
                                  int tipoCoberturaId, int vigenciaMeses,
                                  List<int> descuentoIds = null)
        {
            if (vehiculoIds == null || vehiculoIds.Count == 0)
                throw new ExcepcionNegocio("Debe seleccionar al menos un vehiculo.");
            if (vehiculoIds.Count > 20)
                throw new ExcepcionNegocio("Maximo 20 vehiculos por cotizacion.");
            if (vigenciaMeses <= 0 || vigenciaMeses > 24)
                throw new ExcepcionNegocio("Vigencia debe estar entre 1 y 24 meses.");

            var cliente = _dalCliente.ObtenerPorId(clienteId);
            if (cliente == null || !cliente.Activo) throw new ExcepcionNegocio("Cliente no encontrado o inactivo.");
            if (!cliente.Validado) throw new ExcepcionNegocio("Cliente no validado.");

            var producto = _dalProducto.ObtenerPorId(productoId);
            if (producto == null || !producto.Activo) throw new ExcepcionNegocio("Producto no encontrado o inactivo.");
            if (cliente.Edad < producto.EdadMinima || cliente.Edad > producto.EdadMaxima)
                throw new ExcepcionNegocio($"Edad del cliente ({cliente.Edad}) fuera del rango del producto [{producto.EdadMinima}-{producto.EdadMaxima}].");

            var tipoCob = _dalTC.ObtenerPorId(tipoCoberturaId);
            if (tipoCob == null || !tipoCob.Activo) throw new ExcepcionNegocio("Tipo de cobertura no encontrado o inactivo.");

            var vehiculos = new List<Vehiculo>();
            foreach (var vid in vehiculoIds)
            {
                var v = _dalVehiculo.ObtenerPorId(vid);
                if (v == null || !v.Activo) throw new ExcepcionNegocio($"Vehiculo #{vid} no encontrado o inactivo.");
                if (v.ClienteId != clienteId) throw new ExcepcionNegocio($"Vehiculo {v.Patente} no pertenece al cliente.");
                if (v.AnioFabricacion < producto.AnioMinimoVehiculo)
                    throw new ExcepcionNegocio($"Vehiculo {v.Patente} ({v.AnioFabricacion}) anterior al anio minimo del producto ({producto.AnioMinimoVehiculo}).");

                // Mismo criterio que la emision: un vehiculo con cobertura vigente en
                // otra poliza no se puede cotizar. Se corta aca para no dejar avanzar
                // una cotizacion que despues no va a poder emitirse.
                var otraPoliza = _dalPoliza.PolizaVigenteConVehiculo(v.Id);
                if (otraPoliza != null)
                    throw new ExcepcionNegocio($"El vehiculo {v.Patente} ya esta asegurado en la poliza {otraPoliza}.");

                vehiculos.Add(v);
            }

            var fc = CalcularFactorCliente(cliente);

            var cotVehiculos = new List<CotizacionVehiculo>();
            decimal primaBaseTotal = 0m;
            decimal primaFinalSinDescuentos = 0m;

            foreach (var v in vehiculos)
            {
                var fv = CalcularFactorVehiculo(v, cliente);
                var primaBaseVeh = CalcularPrimaBaseVehiculo(v, producto);
                var primaVehiculo = Math.Round(
                    primaBaseVeh * fc.FactorTotal * fv.factorTotal * (1m + (tipoCob.PorcentajePrima / 100m)),
                    2);

                cotVehiculos.Add(new CotizacionVehiculo
                {
                    VehiculoId = v.Id,
                    Vehiculo = v,
                    PrimaVehiculo = primaVehiculo,
                    FactorAntiguedad = fv.fAntig,
                    FactorTipoVehiculo = fv.fTipo,
                    FactorZona = fv.fZona,
                    FactorVehiculoTotal = fv.factorTotal
                });

                primaBaseTotal += primaBaseVeh;
                primaFinalSinDescuentos += primaVehiculo;
            }

            var descuentosAplicados = new List<CotizacionDescuento>();
            decimal montoDescuentos = 0m;
            if (descuentoIds != null && descuentoIds.Count > 0)
            {
                var topeDescuento = primaFinalSinDescuentos * (DescuentoMaximoPorcentaje / 100m);
                foreach (var did in descuentoIds.Distinct())
                {
                    var d = _dalDesc.ObtenerPorId(did);
                    if (d == null || !d.Activo) continue;
                    var calc = FactoryCalculadorDescuento.Crear(d);
                    if (!calc.EsAplicable(primaFinalSinDescuentos, cliente, vehiculos.Count)) continue;

                    var monto = calc.Calcular(primaFinalSinDescuentos);
                    if (montoDescuentos + monto > topeDescuento)
                        monto = Math.Max(0m, topeDescuento - montoDescuentos);
                    if (monto <= 0m) continue;

                    descuentosAplicados.Add(new CotizacionDescuento
                    {
                        DescuentoId = d.Id,
                        Descuento = d,
                        MontoAplicado = monto
                    });
                    montoDescuentos += monto;
                    if (montoDescuentos >= topeDescuento) break;
                }
            }

            var primaFinal = Math.Max(0m, primaFinalSinDescuentos - montoDescuentos);

            var cotizacion = new CotizacionBuilder()
                .ConCliente(clienteId)
                .ConProducto(productoId)
                .ConTipoCobertura(tipoCoberturaId)
                .ConVigencia(vigenciaMeses)
                .ConFactorCliente(fc)
                .ConVehiculos(cotVehiculos)
                .ConDescuentos(descuentosAplicados, montoDescuentos)
                .ConPrimas(primaBaseTotal, primaFinal)
                .Build();

            _dal.Alta(cotizacion);
            cotizacion.DVH = VerificadorIntegridad.CalcularDVH(cotizacion);
            _dal.ActualizarDVH(cotizacion.Id, cotizacion.DVH);
            VerificadorIntegridad.RecalcularDVVCotizacion();

            // Cargar relaciones para respuesta
            cotizacion.Cliente = cliente;
            cotizacion.Producto = producto;
            cotizacion.TipoCobertura = tipoCob;

            BO_Bitacora.LogAlta("Cotizacion",
                $"Cotizacion #{cotizacion.Id} cliente={clienteId} prod={productoId} cob={tipoCoberturaId} " +
                $"vehiculos={vehiculos.Count} primaFinal={primaFinal:C2}");

            return cotizacion;
        }

        public void CambiarEstado(int cotizacionId, EstadoCotizacion nuevoEstado)
        {
            _dal.ActualizarEstado(cotizacionId, nuevoEstado, Auditoria.UsuarioActual());
            var c = _dal.ObtenerPorId(cotizacionId, incluirRelaciones: false);
            if (c != null)
            {
                c.DVH = VerificadorIntegridad.CalcularDVH(c);
                _dal.ActualizarDVH(cotizacionId, c.DVH);
            }
            VerificadorIntegridad.RecalcularDVVCotizacion();
            BO_Bitacora.LogModificacion("Cotizacion",
                $"Cambio estado Cotizacion #{cotizacionId} a {nuevoEstado}");
        }

        private FactorRiesgoCliente CalcularFactorCliente(Cliente c)
        {
            var fEdad = ObtenerMultiplicadorEdad(c.Edad);
            var fAntec = ObtenerMultiplicadorAntecedentes(c.CantidadSiniestros);
            var fHist = c.AntecedentesNegativos
                ? (BuscarFactor(TipoFactor.Historial, "CON_OBS")?.Multiplicador ?? 1.10m)
                : (BuscarFactor(TipoFactor.Historial, "LIMPIO")?.Multiplicador ?? 0.95m);

            return new FactorRiesgoCliente
            {
                FactorEdad = fEdad,
                FactorAntecedentes = fAntec,
                FactorHistorial = fHist,
                FactorTotal = Math.Round(fEdad * fAntec * fHist, 4)
            };
        }

        private (decimal fAntig, decimal fTipo, decimal fZona, decimal factorTotal) CalcularFactorVehiculo(Vehiculo v, Cliente cliente)
        {
            var antig = v.AntiguedadAnios;
            var fAntig = ObtenerMultiplicadorAntiguedad(antig);
            var fTipo = BuscarFactor(TipoFactor.TipoVehiculo, (v.TipoVehiculo ?? "SEDAN").ToUpperInvariant())?.Multiplicador ?? 1m;
            var fZona = ObtenerMultiplicadorZona(cliente?.CodigoPostal);
            return (fAntig, fTipo, fZona, Math.Round(fAntig * fTipo * fZona, 4));
        }

        private decimal CalcularPrimaBaseVehiculo(Vehiculo v, Producto producto)
        {
            var prima = producto.PrimaBase;
            if (v.ValorAsegurado.HasValue && v.ValorAsegurado.Value > 0)
            {
                var ajuste = v.ValorAsegurado.Value / ValorReferenciaMercado;
                ajuste = Math.Max(0.5m, Math.Min(2.0m, ajuste));
                prima = prima * ajuste;
            }
            return Math.Max(PrimaMinimaPorVehiculo, Math.Round(prima, 2));
        }

        private decimal ObtenerMultiplicadorEdad(int edad)
        {
            // Buscar el rango que aplica
            var todos = _dalFactor.ListarPorTipo(TipoFactor.Edad);
            var f = todos.FirstOrDefault(x => RangoIncluyeValor(x.Clave, edad));
            return f?.Multiplicador ?? 1m;
        }

        private decimal ObtenerMultiplicadorAntiguedad(int anios)
        {
            var todos = _dalFactor.ListarPorTipo(TipoFactor.AntiguedadVehiculo);
            var f = todos.FirstOrDefault(x => RangoIncluyeValor(x.Clave, anios));
            return f?.Multiplicador ?? 1m;
        }

        private decimal ObtenerMultiplicadorAntecedentes(int siniestros)
        {
            var todos = _dalFactor.ListarPorTipo(TipoFactor.Antecedentes);
            var clave = siniestros >= 4 ? "4+" : siniestros.ToString();
            return todos.FirstOrDefault(x => x.Clave == clave)?.Multiplicador ?? 1m;
        }

        private decimal ObtenerMultiplicadorZona(string zonaCp)
        {
            var clave = string.IsNullOrEmpty(zonaCp) ? "INTERIOR" : zonaCp;
            return BuscarFactor(TipoFactor.Zona, clave)?.Multiplicador ?? 1m;
        }

        private FactorRiesgo BuscarFactor(TipoFactor tipo, string clave) => _dalFactor.Buscar(tipo, clave);

        private static bool RangoIncluyeValor(string clave, int valor)
        {
            if (string.IsNullOrEmpty(clave)) return false;
            if (clave.Contains("-"))
            {
                var partes = clave.Split('-');
                if (partes.Length == 2 && int.TryParse(partes[0], out int min) && int.TryParse(partes[1], out int max))
                    return valor >= min && valor <= max;
            }
            else if (clave.EndsWith("+"))
            {
                if (int.TryParse(clave.TrimEnd('+'), out int min)) return valor >= min;
            }
            else if (int.TryParse(clave, out int unico))
            {
                return valor == unico;
            }
            return false;
        }
    }
}
