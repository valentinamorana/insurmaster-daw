using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Siniestros (M-01): denuncia sobre una poliza, evaluacion, resolucion y pago.
    //  - Se denuncia solo sobre una poliza que estaba vigente el dia en que ocurrio y
    //    para un vehiculo cubierto por ella ese dia.
    //  - Denunciado -> EnEvaluacion -> Aprobado o Rechazado; Aprobado -> Pagado. Cada
    //    cambio lleva comentario y queda en el historial y en la bitacora.
    //  - La cantidad de siniestros de un cliente (factor de antecedentes y descuento de
    //    buen conductor) no se carga a mano: son los aprobados o pagados de los ultimos
    //    SINIESTROS_ANIOS anios.
    public class BO_Siniestro
    {
        public const string PatenteDenunciar = CodigoPatente.DenunciarSiniestro;
        public const string PatenteResolver = CodigoPatente.ResolverSiniestro;
        public const string ClaveAnios = "SINIESTROS_ANIOS";
        public const int AniosPorDefecto = 5;
        public const int AniosMinimo = 1;
        public const int AniosMaximo = 20;
        public const int MaxLargoTexto = 1000;
        public const decimal MontoMaximo = 9999999999.99m;
        // Mismo texto que pone el script 014.
        internal const string DescripcionHistorico = "Migrado del valor manual";
        private const string Modulo = "Siniestros";

        private readonly DAL_Siniestro _dal = new DAL_Siniestro();

        // DATETIME redondea a 1/300 s: sin fracciones, lo que se muestra es lo guardado.
        private static DateTime Ahora()
        {
            var a = DateTime.Now;
            return new DateTime(a.Year, a.Month, a.Day, a.Hour, a.Minute, a.Second);
        }

        private static void ExigirVer()
        {
            if (!BO_Usuario.ActorTienePatente(PatenteDenunciar)) BO_Usuario.ExigirPatente(PatenteResolver);
        }

        // ---- Consulta ----

        public List<Siniestro> Listar(FiltroSiniestro filtro)
        {
            ExigirVer();
            return _dal.Listar(filtro ?? new FiltroSiniestro());
        }

        public Siniestro ObtenerDetalle(int id, out List<SiniestroHistorial> historial)
        {
            ExigirVer();
            var s = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_NO_EXISTE"));
            historial = _dal.Historial(id);
            return s;
        }

        // Poliza y vehiculos (tambien los dados de baja: pudieron estar cubiertos ese dia).
        public Poliza PolizaParaDenunciar(int polizaId)
        {
            BO_Usuario.ExigirPatente(PatenteDenunciar);
            var p = new DAL_Poliza().ObtenerPorId(polizaId);
            if (p == null || !p.Activo) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));
            return p;
        }

        // ---- Denuncia ----

        public Siniestro Denunciar(int polizaId, int vehiculoId, DateTime fechaOcurrencia, TipoSiniestro tipo,
                                   string descripcion, decimal montoEstimado)
        {
            BO_Usuario.ExigirPatente(PatenteDenunciar);
            return DenunciarSinControlDePermiso(polizaId, vehiculoId, fechaOcurrencia, tipo, descripcion, montoEstimado);
        }

        // Sin control de permiso: solo para la semilla y los datos de demo.
        internal Siniestro DenunciarSinControlDePermiso(int polizaId, int vehiculoId, DateTime fechaOcurrencia,
                                                        TipoSiniestro tipo, string descripcion, decimal montoEstimado)
        {
            descripcion = ExigirTexto(descripcion, "SINIESTROS_LBL_DESCRIPCION", "ERR_SINIESTRO_DESCRIPCION");
            if (!Enum.IsDefined(typeof(TipoSiniestro), tipo)) throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_TIPO"));
            ExigirMonto(montoEstimado);
            fechaOcurrencia = fechaOcurrencia.Date;
            if (fechaOcurrencia > DateTime.Today) throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_FECHA_FUTURA"));

            var poliza = new DAL_Poliza().ObtenerPorId(polizaId);
            if (poliza == null || !poliza.Activo) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));
            var vehiculo = poliza.Vehiculos.FirstOrDefault(v => v.VehiculoId == vehiculoId)
                           ?? throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_VEHICULO_AJENO"));

            var versiones = new DAL_PolizaVersion().ListarPorPoliza(polizaId);
            var version = VersionVigente(versiones, fechaOcurrencia)
                          ?? throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_POLIZA_NO_VIGENTE", Textos.Fecha(fechaOcurrencia)));
            if (!CubiertoEn(version, versiones, vehiculo, fechaOcurrencia))
                throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_VEHICULO_SIN_COBERTURA", vehiculo.Vehiculo?.Patente, Textos.Fecha(fechaOcurrencia)));

            var s = new Siniestro
            {
                ClienteId = poliza.ClienteId, PolizaId = polizaId, VehiculoId = vehiculoId,
                FechaOcurrencia = fechaOcurrencia, FechaDenuncia = Ahora(), Tipo = tipo,
                Descripcion = descripcion, MontoEstimado = decimal.Round(montoEstimado, 2), Estado = EstadoSiniestro.Denunciado
            };
            if (_dal.Alta(s, Auditoria.UsuarioActual(), "Denuncia del siniestro") == 0)
                throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_DUPLICADO"));
            BO_Bitacora.LogAlta(Modulo, $"Siniestro {s.Numero} ({tipo}) denunciado sobre la póliza {poliza.NumeroPoliza}, vehículo {vehiculo.Vehiculo?.Patente}");
            return s;
        }

        // Version de la poliza que regia ese dia, si la poliza estaba vigente. Se mira el
        // historial inmutable y no el estado de hoy: una poliza cancelada en marzo cubria en
        // febrero, y una suspendida entre dos fechas no cubria en el medio. Si ese dia hubo
        // mas de un endoso, vale el ultimo.
        internal static PolizaVersion VersionVigente(IEnumerable<PolizaVersion> versiones, DateTime dia)
        {
            var v = versiones.Where(x => x.FechaVigencia.Date <= dia.Date).OrderByDescending(x => x.NumeroRevision).FirstOrDefault();
            if (v == null || (v.Estado != EstadoPoliza.Vigente && v.Estado != EstadoPoliza.Renovada)) return null;
            return v.FechaInicio.Date <= dia.Date && dia.Date <= v.FechaFin.Date ? v : null;
        }

        // El vehiculo figura en la foto de esa version ("PATENTE:prima;..."). Si su patente no
        // esta en ninguna version, se edito despues: vale su fecha de baja en la poliza.
        internal static bool CubiertoEn(PolizaVersion version, IEnumerable<PolizaVersion> versiones, PolizaVehiculo vehiculo, DateTime dia)
        {
            var patente = vehiculo.Vehiculo?.Patente;
            bool Figura(PolizaVersion v) => (v.SnapshotVehiculos ?? "").Split(';')
                .Any(x => string.Equals(x.Split(':')[0], patente, StringComparison.OrdinalIgnoreCase));
            if (Figura(version)) return true;
            return !versiones.Any(Figura) && (!vehiculo.FechaBaja.HasValue || vehiculo.FechaBaja.Value.Date > dia.Date);
        }

        // ---- Evaluacion, resolucion y pago ----

        public static bool TransicionValida(EstadoSiniestro de, EstadoSiniestro a)
        {
            switch (de)
            {
                case EstadoSiniestro.Denunciado: return a == EstadoSiniestro.EnEvaluacion;
                case EstadoSiniestro.EnEvaluacion: return a == EstadoSiniestro.Aprobado || a == EstadoSiniestro.Rechazado;
                case EstadoSiniestro.Aprobado: return a == EstadoSiniestro.Pagado;
                default: return false;   // Rechazado y Pagado son finales
            }
        }

        // Un historico ya esta resuelto: no tiene monto ni poliza que pagar.
        public static bool PuedePasarA(Siniestro s, EstadoSiniestro nuevo) => !s.EsHistorico && TransicionValida(s.Estado, nuevo);

        public void CambiarEstado(int id, EstadoSiniestro nuevo, string comentario, decimal? montoAprobado = null)
        {
            BO_Usuario.ExigirPatente(PatenteResolver);
            CambiarEstadoSinControlDePermiso(id, nuevo, comentario, montoAprobado);
        }

        // Sin control de permiso: solo para la semilla y los datos de demo.
        internal void CambiarEstadoSinControlDePermiso(int id, EstadoSiniestro nuevo, string comentario, decimal? montoAprobado = null)
        {
            comentario = ExigirTexto(comentario, "SINIESTROS_LBL_COMENTARIO", "ERR_SINIESTRO_COMENTARIO");
            var s = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_NO_EXISTE"));
            if (!PuedePasarA(s, nuevo))
                throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_TRANSICION", EstadoTexto(s.Estado), EstadoTexto(nuevo)));
            if (nuevo == EstadoSiniestro.Aprobado)
            {
                if (!montoAprobado.HasValue) throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_MONTO_APROBADO"));
                ExigirMonto(montoAprobado.Value);
                montoAprobado = decimal.Round(montoAprobado.Value, 2);
            }
            else montoAprobado = null;

            if (!_dal.CambiarEstado(id, s.Estado, nuevo, montoAprobado, Ahora(), Auditoria.UsuarioActual(), comentario))
                throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_CAMBIADO"));
            BO_Bitacora.LogModificacion(Modulo, $"Siniestro {s.Numero}: {s.Estado} -> {nuevo}"
                + (montoAprobado.HasValue ? " por " + Formato.Moneda(montoAprobado) : ""));
        }

        // ---- Cantidad de siniestros del cliente ----

        // Primer dia que cuenta. Lo usa tambien la vista VW_ClienteCompleto (en SQL).
        internal static DateTime DesdeQueCuentan() => DateTime.Today.AddYears(-BO_Configuracion.Entero(ClaveAnios));

        internal static void Completar(Cliente c)
        {
            if (c != null) c.CantidadSiniestros = new DAL_Siniestro().ContarQueCuentan(c.Id, DesdeQueCuentan());
        }

        internal static void Completar(List<Cliente> clientes)
        {
            if (clientes.Count == 0) return;
            var porCliente = new DAL_Siniestro().ContarQueCuentanPorCliente(DesdeQueCuentan());
            foreach (var c in clientes)
                c.CantidadSiniestros = porCliente.TryGetValue(c.Id, out var n) ? n : 0;
        }

        // Siniestros anteriores al sistema (semilla y datos de demo): iguales a los que deja
        // el script 014 al migrar la cantidad que se cargaba a mano.
        internal void RegistrarHistoricos(int clienteId, int cantidad)
        {
            for (var i = 0; i < cantidad; i++)
            {
                var ahora = Ahora();
                _dal.Alta(new Siniestro
                {
                    ClienteId = clienteId, FechaOcurrencia = ahora.Date, FechaDenuncia = ahora, Tipo = TipoSiniestro.Otro,
                    Descripcion = DescripcionHistorico, Estado = EstadoSiniestro.Aprobado, EsHistorico = true
                }, null, DescripcionHistorico);
            }
        }

        // Siniestro rechazado de ejemplo (demo de alteracion: pasarlo a Aprobado por SQL lo
        // detecta el DVH y, ademas, sube la prima del cliente).
        internal void RegistrarRechazadoDeEjemplo(int polizaId, int vehiculoId)
        {
            var s = DenunciarSinControlDePermiso(polizaId, vehiculoId, DateTime.Today, TipoSiniestro.Granizo,
                "Abolladuras en el techo y el capot por granizo.", 450000m);
            CambiarEstadoSinControlDePermiso(s.Id, EstadoSiniestro.EnEvaluacion, "Se pidió el peritaje del vehículo.");
            CambiarEstadoSinControlDePermiso(s.Id, EstadoSiniestro.Rechazado, "El peritaje indica que los golpes son anteriores a la póliza.");
        }

        // ---- Auxiliares ----

        private static string EstadoTexto(EstadoSiniestro e) => Textos.T("ESTADOSINIESTRO_" + e.ToString().ToUpperInvariant());

        private static string ExigirTexto(string valor, string claveCampo, string claveFalta)
        {
            valor = (valor ?? "").Trim();
            if (valor.Length == 0) throw new ExcepcionNegocio(Textos.T(claveFalta));
            ValidacionTexto.ExigirTextoLibre(valor, claveCampo, MaxLargoTexto);
            return valor;
        }

        private static void ExigirMonto(decimal monto)
        {
            if (decimal.Round(monto, 2) <= 0 || monto > MontoMaximo) throw new ExcepcionNegocio(Textos.T("ERR_SINIESTRO_MONTO"));
        }
    }
}
