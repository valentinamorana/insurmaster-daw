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

        // Sin cliente/producto: para contar e indicadores (Dashboard).
        public List<Cotizacion> ListarSinRelaciones() => _dal.Listar(incluirRelaciones: false);

        // Para la grilla: solo cliente y producto, leidos una vez en total y no por
        // fila (Listar() hace 6 consultas por cotizacion y tarda segundos).
        public List<Cotizacion> ListarResumen()
        {
            var lista = _dal.Listar(incluirRelaciones: false);
            var clientes = _dalCliente.Listar(incluirInactivos: true).ToDictionary(c => c.Id);
            var productos = _dalProducto.Listar(incluirInactivos: true).ToDictionary(p => p.Id);
            foreach (var c in lista)
            {
                clientes.TryGetValue(c.ClienteId, out var cliente);
                productos.TryGetValue(c.ProductoId, out var producto);
                c.Cliente = cliente;
                c.Producto = producto;
            }
            return lista;
        }
        public List<Cotizacion> ListarPorCliente(int clienteId) => _dal.ListarPorCliente(clienteId);
        public Cotizacion ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        // Auditoria A-04: la pagina ya controla la patente (PatenteCotizar); la BO la repite.
        public Cotizacion Cotizar(int clienteId, List<int> vehiculoIds, int productoId,
                                  int tipoCoberturaId, int vigenciaMeses,
                                  List<int> descuentoIds = null)
        {
            BO_Usuario.ExigirPatente(PatenteCotizar);
            return CotizarSinControlDePermiso(clienteId, vehiculoIds, productoId, tipoCoberturaId, vigenciaMeses, descuentoIds);
        }

        // Solo para la semilla y los datos de demo, que cotizan sin sesion.
        internal Cotizacion CotizarSinControlDePermiso(int clienteId, List<int> vehiculoIds, int productoId,
                                  int tipoCoberturaId, int vigenciaMeses,
                                  List<int> descuentoIds = null)
        {
            if (vehiculoIds == null || vehiculoIds.Count == 0)
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_SIN_VEHICULOS"));
            if (vehiculoIds.Count > 20)
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_MAX_VEHICULOS"));
            if (vigenciaMeses <= 0 || vigenciaMeses > 24)
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VIGENCIA"));

            var cliente = _dalCliente.ObtenerPorId(clienteId);
            if (cliente == null || !cliente.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_CLIENTE"));
            BO_Siniestro.Completar(cliente);   // antecedentes y descuento de buen conductor
            if (!cliente.Validado) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_CLIENTE_NO_VALIDADO"));
            // "Requiere aprobacion especial" se cargaba en el cliente pero nadie lo
            // consultaba. La aprobacion es que la cotizacion la haga quien puede
            // endosar (supervisor / administrador).
            if (cliente.RequiereAprobacionEspecial && !BO_Usuario.ActorTienePatente(PatenteAprobacion))
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_REQUIERE_APROBACION"));

            var producto = _dalProducto.ObtenerPorId(productoId);
            if (producto == null || !producto.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_PRODUCTO"));
            if (cliente.Edad < producto.EdadMinima || cliente.Edad > producto.EdadMaxima)
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_EDAD", cliente.Edad, producto.EdadMinima, producto.EdadMaxima));

            var tipoCob = _dalTC.ObtenerPorId(tipoCoberturaId);
            if (tipoCob == null || !tipoCob.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_COBERTURA"));

            var vehiculos = new List<Vehiculo>();
            foreach (var vid in vehiculoIds)
            {
                var v = _dalVehiculo.ObtenerPorId(vid);
                if (v == null || !v.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO", vid));
                if (v.ClienteId != clienteId) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO_AJENO", v.Patente));
                ValidarVehiculoParaProducto(v, producto);

                // Mismo criterio que la emision: un vehiculo con cobertura vigente en
                // otra poliza no se puede cotizar. Se corta aca para no dejar avanzar
                // una cotizacion que despues no va a poder emitirse.
                var otraPoliza = _dalPoliza.PolizaVigenteConVehiculo(v.Id);
                if (otraPoliza != null)
                    throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO_ASEGURADO", v.Patente, otraPoliza));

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
                var primaVehiculo = PrimaDeVehiculo(primaBaseVeh, fc.FactorTotal, fv.factorTotal, tipoCob);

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
                    if (d.RequiereAprobacion && !BO_Usuario.ActorTienePatente(PatenteAprobacion))
                        throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_DESCUENTO_APROBACION", d.Nombre));
                    var calc = FactoryCalculadorDescuento.Crear(d);
                    if (!calc.EsAplicable(primaFinalSinDescuentos, cliente, vehiculos)) continue;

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

            // Alta (con su detalle) + DVH + DVV atomicos y serializados por tabla (ver
            // VerificadorIntegridad.EscribirProtegido). DAL_Cotizacion.Alta participa
            // de esta transaccion en vez de abrir la suya.
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Alta(cotizacion);
                VerificadorIntegridad.SellarCotizacion(cotizacion.Id);
            }, VerificadorIntegridad.TablaCotizacion);
            cotizacion.DVH = VerificadorIntegridad.CalcularDVH(cotizacion);

            // Cargar relaciones para respuesta
            cotizacion.Cliente = cliente;
            cotizacion.Producto = producto;
            cotizacion.TipoCobertura = tipoCob;

            BO_Bitacora.LogAlta("Cotizacion",
                $"Cotización #{cotizacion.Id} cliente={clienteId} prod={productoId} cob={tipoCoberturaId} " +
                $"vehículos={vehiculos.Count} primaFinal={primaFinal:C2}");

            return cotizacion;
        }

        // Quien puede aprobar lo que "requiere aprobacion" (clientes y descuentos).
        internal const string PatenteAprobacion = CodigoPatente.EndosarPoliza;
        public const string PatenteCotizar = CodigoPatente.Cotizar;

        // Reglas del producto sobre el vehiculo. Las comparten la cotizacion y el
        // alta de un vehiculo en una poliza ya emitida.
        internal static void ValidarVehiculoParaProducto(Vehiculo v, Producto producto)
        {
            if (v.AnioFabricacion < producto.AnioMinimoVehiculo)
                throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO_ANIO", v.Patente, v.AnioFabricacion, producto.AnioMinimoVehiculo));
            ValidarTipoParaProducto(v, producto);
        }

        internal static void ValidarTipoParaProducto(Vehiculo v, Producto producto)
        {
            // Un producto de motos solo cubre motos y uno de autos no las cubre.
            // Sin esto un sedan se cotizaba con la prima base (menor) de moto.
            var esMoto = string.Equals(v.TipoVehiculo, "MOTO", StringComparison.OrdinalIgnoreCase);
            var productoDeMoto = string.Equals(producto.TipoSeguro, "MOTO", StringComparison.OrdinalIgnoreCase);
            if (esMoto != productoDeMoto)
                throw new ExcepcionNegocio(Textos.T(
                    productoDeMoto ? "ERR_COTIZACION_PRODUCTO_SOLO_MOTO" : "ERR_COTIZACION_PRODUCTO_SIN_MOTO",
                    v.Patente, producto.Nombre));
        }

        private static decimal PrimaDeVehiculo(decimal primaBaseVeh, decimal factorCliente, decimal factorVehiculo, TipoCobertura tipoCob) =>
            Math.Round(primaBaseVeh * factorCliente * factorVehiculo * (1m + (tipoCob.PorcentajePrima / 100m)), 2);

        // Prima (anual) de un vehiculo con las mismas reglas de la cotizacion. La
        // usa el endoso de alta de vehiculo: antes esa prima se escribia a mano.
        public decimal CalcularPrimaVehiculo(Cliente cliente, Vehiculo v, Producto producto, TipoCobertura tipoCob)
        {
            BO_Siniestro.Completar(cliente);
            var fc = CalcularFactorCliente(cliente);
            var fv = CalcularFactorVehiculo(v, cliente);
            return PrimaDeVehiculo(CalcularPrimaBaseVehiculo(v, producto), fc.FactorTotal, fv.factorTotal, tipoCob);
        }

        // ---------- Estado efectivo ----------
        // Ningun proceso pasa las cotizaciones a "Vencida": el estado guardado sigue
        // Activa aunque la vigencia ya haya pasado. El estado real de negocio se
        // calcula aca (igual que BO_Poliza.EstadoEfectivo) para que la grilla, el
        // filtro, el orden y el Dashboard usen el mismo criterio y no uno cada pagina.

        public static bool EstaVencida(EstadoCotizacion estado, DateTime vigenteHasta) =>
            estado == EstadoCotizacion.Activa && vigenteHasta.Date < DateTime.Today;

        public static EstadoCotizacion EstadoEfectivo(EstadoCotizacion estado, DateTime vigenteHasta) =>
            EstaVencida(estado, vigenteHasta) ? EstadoCotizacion.Vencida : estado;

        public static EstadoCotizacion EstadoEfectivo(Cotizacion c) => EstadoEfectivo(c.Estado, c.VigenteHasta);

        // Una cotizacion se puede convertir en poliza solo si sigue activa y no vencio.
        // El permiso del usuario (EMITIR_POLIZA) lo controla la pagina: esto es solo
        // la regla sobre la cotizacion.
        public static bool PuedeEmitir(EstadoCotizacion estado, DateTime vigenteHasta) =>
            EstadoEfectivo(estado, vigenteHasta) == EstadoCotizacion.Activa;

        public static bool PuedeEmitir(Cotizacion c) => c != null && c.Activo && PuedeEmitir(c.Estado, c.VigenteHasta);

        public void CambiarEstado(int cotizacionId, EstadoCotizacion nuevoEstado)
        {
            BO_Usuario.ExigirPatente(PatenteCotizar);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.ActualizarEstado(cotizacionId, nuevoEstado, Auditoria.UsuarioActual());
                VerificadorIntegridad.SellarCotizacion(cotizacionId);
            }, VerificadorIntegridad.TablaCotizacion);
            BO_Bitacora.LogModificacion("Cotizacion",
                $"Cambio estado Cotización #{cotizacionId} a {nuevoEstado}");
        }

        private FactorRiesgoCliente CalcularFactorCliente(Cliente c)
        {
            var fEdad = ObtenerMultiplicadorEdad(c.Edad);
            var fAntec = ObtenerMultiplicadorAntecedentes(c.CantidadSiniestros);
            var fHist = c.AntecedentesNegativos
                ? (BuscarFactor(TipoFactor.Historial, BO_FactorRiesgo.ClaveHistorialConObs)?.Multiplicador ?? 1.10m)
                : (BuscarFactor(TipoFactor.Historial, BO_FactorRiesgo.ClaveHistorialLimpio)?.Multiplicador ?? 0.95m);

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
            var clave = ClaveAntecedentes(siniestros);
            return todos.FirstOrDefault(x => x.Clave == clave)?.Multiplicador ?? 1m;
        }

        // A partir de esta cantidad de siniestros todos caen en la misma clave ("4+").
        internal const int SiniestrosTope = 4;

        // Clave del factor de antecedentes para una cantidad de siniestros: "0".."3"
        // o "4+". BO_FactorRiesgo valida las claves contra esto, asi que una clave que
        // el calculo nunca buscaria (ej. "5" o "2-3") se rechaza al cargarla.
        internal static string ClaveAntecedentes(int siniestros) =>
            siniestros >= SiniestrosTope ? SiniestrosTope + "+" : siniestros.ToString();

        private decimal ObtenerMultiplicadorZona(string zonaCp)
        {
            var clave = string.IsNullOrEmpty(zonaCp) ? "INTERIOR" : zonaCp;
            return BuscarFactor(TipoFactor.Zona, clave)?.Multiplicador ?? 1m;
        }

        private FactorRiesgo BuscarFactor(TipoFactor tipo, string clave) => _dalFactor.Buscar(tipo, clave);

        private static bool RangoIncluyeValor(string clave, int valor) =>
            TryParseRango(clave, out var min, out var max) && valor >= min && (!max.HasValue || valor <= max.Value);

        // Interpreta la clave de un factor por rango (Edad, AntiguedadVehiculo):
        // "18-25" (de 18 a 25 inclusive), "66+" (66 o mas) o "3" (exactamente 3).
        // Es la unica definicion del formato: la usa el calculo de la prima y la
        // validacion del ABM (BO_FactorRiesgo), para que una clave mal escrita se
        // rechace al guardarla en vez de quedar cargada y no aplicarse nunca.
        internal static bool TryParseRango(string clave, out int min, out int? max)
        {
            min = 0; max = null;
            if (string.IsNullOrWhiteSpace(clave)) return false;
            // Sin signo ni separadores (como antes, se toleran espacios alrededor de cada numero).
            const System.Globalization.NumberStyles soloDigitos =
                System.Globalization.NumberStyles.AllowLeadingWhite | System.Globalization.NumberStyles.AllowTrailingWhite;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (clave.Contains("-"))
            {
                var partes = clave.Split('-');
                if (partes.Length == 2 && int.TryParse(partes[0], soloDigitos, ci, out min) && int.TryParse(partes[1], soloDigitos, ci, out var hasta)
                    && min <= hasta)
                {
                    max = hasta;
                    return true;
                }
            }
            else if (clave.EndsWith("+"))
            {
                if (int.TryParse(clave.Substring(0, clave.Length - 1), soloDigitos, ci, out min)) return true;
            }
            else if (int.TryParse(clave, soloDigitos, ci, out min))
            {
                max = min;
                return true;
            }
            min = 0;
            return false;
        }
    }
}
