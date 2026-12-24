using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CotizadorSeguros.BO.Builders;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.BO.Factories;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Poliza
    {
        private readonly DAL_Poliza _dal = new DAL_Poliza();
        private readonly DAL_Cotizacion _dalCot = new DAL_Cotizacion();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly DAL_PolizaVersion _dalVersion = new DAL_PolizaVersion();

        public List<Poliza> Listar() => _dal.Listar();

        // Sin cliente/producto: para contar e indicadores (Dashboard).
        public List<Poliza> ListarSinRelaciones() => _dal.Listar(incluirRelaciones: false);

        // Para la grilla: solo cliente y producto, leidos una vez en total y no por
        // fila (Listar() hace 4 consultas por poliza).
        public List<Poliza> ListarResumen()
        {
            var lista = _dal.Listar(incluirRelaciones: false);
            var clientes = new DAL_Cliente().Listar(incluirInactivos: true).ToDictionary(c => c.Id);
            var productos = new DAL_Producto().Listar(incluirInactivos: true).ToDictionary(p => p.Id);
            foreach (var p in lista)
            {
                clientes.TryGetValue(p.ClienteId, out var cliente);
                productos.TryGetValue(p.ProductoId, out var producto);
                p.Cliente = cliente;
                p.Producto = producto;
            }
            return lista;
        }
        public Poliza ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        // La pagina ya controla el permiso; la BO lo repite (defensa en profundidad).
        public Poliza Emitir(int cotizacionId, string formaPago = "CONTADO")
        {
            ExigirPatente(CodigoPatente.EmitirPoliza);
            return EmitirSinControlDePermiso(cotizacionId, formaPago);
        }

        private static void ExigirPatente(string codigo)
        {
            if (!BO_Usuario.ActorTienePatente(codigo)) throw new ExcepcionNegocio(Textos.T("ERR_SIN_PERMISO"));
        }

        // Solo para la semilla (DatosSemilla), que emite sin sesion al crear la base.
        // conCuotas false: los datos de demo historicos, que se emiten hoy y se llevan a otra
        // fecha; como las polizas anteriores a M-04, no entran en el control de mora.
        internal Poliza EmitirSinControlDePermiso(int cotizacionId, string formaPago, bool conCuotas = true)
        {
            var c = _dalCot.ObtenerPorId(cotizacionId);
            if (c == null) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_COTIZACION_NO_EXISTE"));

            // Validaciones rapidas (sin lock), para cortar antes de armar nada. Se
            // repiten dentro de la transaccion, que es la que vale.
            if (c.Estado != EstadoCotizacion.Activa) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_COTIZACION_INACTIVA"));
            if (c.VigenteHasta < DateTime.Today) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_COTIZACION_VENCIDA"));

            var poliza = PolizaFactory.CrearDesdeCotizacion(c, formaPago);

            // Atomico: alta de poliza + endoso + version + conversion de la cotizacion
            // (y sus DVH/DVV) van en una sola transaccion. Si algo falla, rollback total.
            try
            {
                using (var uow = new UnidadDeTrabajo())
                {
                    // Locks de integridad de las tablas con DVH propio que se escriben,
                    // antes de la primera escritura. El de Poliza ademas serializa las
                    // emisiones y endosos: el control de "vehiculo ya asegurado" de
                    // abajo no se puede cruzar con otra emision del mismo vehiculo.
                    VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaCotizacion,
                        VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);

                    // La cotizacion pasa a Convertida SOLO si sigue Activa, y eso se
                    // decide en la base: antes la validacion se hacia fuera de la
                    // transaccion y un doble clic emitia dos polizas. La segunda espera
                    // el lock de la fila y, cuando sigue, ya no la encuentra Activa.
                    if (!_dalCot.ConvertirSiActiva(cotizacionId, Auditoria.UsuarioActual()))
                        throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_COTIZACION_INACTIVA"));

                    // Entre la cotizacion (vale 15 dias) y la emision, el cliente o un vehiculo
                    // pudieron darse de baja, o el vehiculo entrar en otra poliza.
                    ValidarTitularYVehiculos(poliza);

                    _dal.Alta(poliza);
                    // DVH sobre la fila guardada, no sobre el objeto (ver SellarPoliza).
                    poliza.DVH = VerificadorIntegridad.SellarPoliza(poliza.Id);

                    var endosoEmision = new EndosoPoliza
                    {
                        PolizaId = poliza.Id,
                        TipoEndoso = TipoEndoso.Activar,
                        FechaEndoso = DateTime.Now,
                        EmitidoPor = Auditoria.UsuarioActual(),
                        Motivo = Textos.T("ENDOSO_MOTIVO_EMISION"),
                        DatosNuevos = $"NumeroPoliza={poliza.NumeroPoliza};Prima={poliza.Prima:F2}"
                    };
                    _dalEndoso.Alta(endosoEmision);

                    // Version inmutable rev 0 (emision). El head queda como estado actual.
                    GuardarVersion(poliza, TipoEndoso.Activar, endosoEmision.Id, "EMISION",
                        poliza.FechaInicio, primaAjuste: 0m, motivo: Textos.T("ENDOSO_MOTIVO_EMISION"));

                    VerificadorIntegridad.SellarCotizacion(cotizacionId);

                    if (conCuotas) new BO_Cuota().Generar(poliza, poliza.FechaInicio, MesesDeVigencia(poliza));

                    uow.Confirmar();
                }
            }
            // Respaldo del indice UX_Poliza_Cotizacion: si aun asi llegara una segunda
            // poliza de la misma cotizacion, la base la rechaza.
            catch (System.Data.SqlClient.SqlException ex) when ((ex.Number == 2601 || ex.Number == 2627)
                                                                && ex.Message.Contains(DAL_Poliza.IndiceCotizacionUnica))
            {
                throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_COTIZACION_INACTIVA"));
            }

            BO_Bitacora.LogEmision(poliza.Id, poliza.NumeroPoliza, poliza.Prima);
            return poliza;
        }

        // El titular tiene que estar activo, y cada vehiculo activo, seguir siendo del
        // titular y no tener cobertura en otra poliza. Se controla siempre que una poliza
        // empieza (o vuelve) a cubrir: al emitir, al renovar y al deshacer una cancelacion.
        internal static void ValidarTitularYVehiculos(Poliza p)
        {
            var cliente = new DAL_Cliente().ObtenerPorId(p.ClienteId);
            if (cliente == null || !cliente.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_CLIENTE"));

            // Producto y cobertura dados de baja (con cotizaciones todavia abiertas o
            // polizas a renovar): antes se emitia igual con un producto borrado.
            var producto = new DAL_Producto().ObtenerPorId(p.ProductoId);
            if (producto == null || !producto.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_PRODUCTO"));
            var cobertura = new DAL_TipoCobertura().ObtenerPorId(p.TipoCoberturaId);
            if (cobertura == null || !cobertura.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_COBERTURA"));
            var dalVehiculo = new DAL_Vehiculo();
            var dalPoliza = new DAL_Poliza();
            foreach (var pv in (p.Vehiculos ?? new List<PolizaVehiculo>()).Where(x => !x.FechaBaja.HasValue))
            {
                var v = dalVehiculo.ObtenerPorId(pv.VehiculoId);
                if (v == null || !v.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO", v?.Patente ?? pv.VehiculoId.ToString()));
                if (v.ClienteId != p.ClienteId) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_VEHICULO_AJENO", v.Patente));
                // El tipo se pudo editar (auto a moto) despues de cotizar o de vencer la poliza.
                if (producto != null) BO_Cotizacion.ValidarTipoParaProducto(v, producto);
                var otraPoliza = dalPoliza.PolizaVigenteConVehiculo(v.Id, p.Id);
                if (otraPoliza != null) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_YA_ASEGURADO", otraPoliza));
            }
        }

        // ========== ENDOSOS ==========

        // Version de la poliza para el control de concurrencia de los endosos: el numero
        // de la proxima revision de PolizaVersion, que avanza con cada endoso y con cada
        // reversion. La pantalla la guarda al mostrar la poliza y la manda con la
        // operacion. No se usa la fecha de modificacion, como en los ABM (Concurrencia):
        // DATETIME redondea a 1/300 s y la revision no se repite nunca.
        public string VersionDe(int polizaId) =>
            _dalVersion.ProximaRevision(polizaId).ToString(CultureInfo.InvariantCulture);

        // Va con el lock de Poliza/PolizaVersion tomado: de dos envios iguales (F5, doble
        // clic) el segundo espera al primero y ya encuentra otra version.
        // Sin version leida (semilla, tests) no hay nada que comparar.
        private void ExigirVersion(int polizaId, string versionLeida)
        {
            if (!string.IsNullOrEmpty(versionLeida) && VersionDe(polizaId) != versionLeida)
                throw new ExcepcionConcurrencia(Textos.T("ERR_POLIZA_MODIFICADA"));
        }

        // Con invoker (la GUI pasa el de la poliza, guardado en Session) el comando
        // queda en su historial y despues se puede deshacer. Sin invoker es un
        // endoso "one-shot": se aplica igual pero no queda para deshacer.
        public void EjecutarEndoso(int polizaId, IPolizaCommand comando, PolizaCommandInvoker invoker = null, string versionLeida = null)
        {
            ExigirPatente(CodigoPatente.EndosarPoliza);
            if (invoker != null && invoker.PolizaId != polizaId)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_INVOKER"));
            var poliza = _dal.ObtenerPorId(polizaId);
            if (poliza == null) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));

            // Una poliza cuya vigencia ya termino solo admite renovarse o cancelarse.
            if (EstaVencida(poliza) && !(comando is RenovarPolizaCommand) && !(comando is CancelarPolizaCommand))
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_VENCIDA", Textos.Fecha(poliza.FechaFin)));

            // Atomico: el cambio del comando + DVH/DVV + version inmutable van juntos.
            using (var uow = new UnidadDeTrabajo())
            {
                // Lock de integridad de Poliza/PolizaVersion antes de escribir, y la
                // poliza se vuelve a leer con el lock tomado: dos endosos simultaneos
                // sobre la misma poliza partian de la misma foto y uno pisaba al otro.
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
                ExigirVersion(polizaId, versionLeida);
                poliza = _dal.ObtenerPorId(polizaId) ?? poliza;
                // Mismo control que arriba, sobre la poliza releida con el lock.
                if (EstaVencida(poliza) && !(comando is RenovarPolizaCommand) && !(comando is CancelarPolizaCommand))
                    throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_VENCIDA", Textos.Fecha(poliza.FechaFin)));

                AplicarEndoso(poliza, comando, invoker);
                uow.Confirmar();
            }

            // Recien con la transaccion confirmada el comando entra al historial: antes
            // entraba al ejecutarse y, si algo fallaba despues (DVH, version, commit),
            // quedaba para "deshacer" un endoso que nunca se grabo.
            // Se guarda el endoso releido (tipo y fecha como quedaron en la base) para
            // reconocerlo despues al deshacer. Si la relectura falla, el endoso ya esta
            // grabado: entra igual, y se lo reconoce por Id y tipo.
            if (invoker != null)
            {
                EndosoPoliza grabado = null;
                try { if (comando.EndosoId.HasValue) grabado = _dalEndoso.ObtenerPorId(comando.EndosoId.Value); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Endoso] no se pudo releer el endoso #" + comando.EndosoId + ": " + ex.Message); }
                invoker.Registrar(comando, grabado);
            }

            BO_Bitacora.LogEndoso(comando.GetType().Name, polizaId,
                $"póliza={poliza.NumeroPoliza ?? polizaId.ToString()} estado={poliza.Estado}");
        }

        // El cambio del comando, su DVH y la version nueva. Va dentro de una transaccion con
        // los locks de Poliza y PolizaVersion tomados y la poliza leida despues de tomarlos.
        private void AplicarEndoso(Poliza poliza, IPolizaCommand comando, PolizaCommandInvoker invoker)
        {
            var primaAntes = poliza.Prima;
            if (invoker != null) invoker.EjecutarComando(comando, poliza);
            else comando.Ejecutar(poliza);

            // Sobre la fila guardada: las fechas que pone el comando (DateTime.Now)
            // vuelven de la columna DATETIME redondeadas.
            poliza.DVH = VerificadorIntegridad.SellarPoliza(poliza.Id);

            // Nueva revision inmutable, con prima diferencial prorrateada por dias restantes.
            // La renovacion no cambia la prima anual: lo que se cobra es el periodo que se agrega.
            var vigencia = DateTime.Today;
            var ajuste = comando is RenovarPolizaCommand renovacion
                ? PrimaDelPeriodo(poliza.Prima, renovacion.Meses)
                : CalcularAjusteProrrateado(poliza, primaAntes, poliza.Prima, vigencia);
            GuardarVersion(poliza, comando.TipoEndoso, comando.EndosoId, null, vigencia, ajuste, comando.Descripcion);
        }

        // ---- Mora (M-04): los mismos endosos, pedidos por el sistema ----

        // Suspende por mora. Con el lock tomado se vuelve a mirar todo: si ya no corresponde
        // (la suspendieron, la pagaron, vencio) devuelve null y no cambia nada.
        internal Poliza SuspenderPorMora(int polizaId)
        {
            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
                var p = _dal.ObtenerPorId(polizaId);
                if (p == null || !p.Activo || EstaVencida(p)
                    || (p.Estado != EstadoPoliza.Vigente && p.Estado != EstadoPoliza.Renovada)
                    || !new BO_Cuota().EstaEnMora(polizaId)) return null;
                AplicarEndoso(p, new SuspenderPolizaCommand(BO_Cuota.MotivoMora), null);
                ActualizarEstadoPago(polizaId, EstadoPagoPoliza.EnMora);
                uow.Confirmar();
                return p;
            }
        }

        // Dentro de la transaccion del pago (BO_Cuota), con los locks tomados. Solo si esta
        // suspendida por mora: una suspension por otro motivo la levanta quien endosa.
        internal Poliza ReactivarPorPago(int polizaId)
        {
            var p = _dal.ObtenerPorId(polizaId);
            if (p == null || p.Estado != EstadoPoliza.Suspendida || EstaVencida(p) || !SuspendidaPorMora(polizaId)) return null;
            AplicarEndoso(p, new ActivarPolizaCommand(), null);
            return p;
        }

        // A-19: EstadoPago acompana a las cuotas. Dentro de una transaccion con el lock de
        // Poliza tomado (pago, mora, renovacion): relee la fila, la guarda y la sella.
        // Null (poliza sin cuotas) o el mismo valor no escriben nada.
        internal void ActualizarEstadoPago(int polizaId, string estadoPago)
        {
            if (estadoPago == null) return;
            var p = _dal.ObtenerPorId(polizaId, incluirRelaciones: false);
            if (p == null || p.EstadoPago == estadoPago) return;
            p.EstadoPago = estadoPago;
            Auditoria.AsignarModificacion(p);
            _dal.Actualizar(p);
            VerificadorIntegridad.SellarPoliza(polizaId);
        }

        // El ultimo Suspender que sigue en pie fue por mora?
        private bool SuspendidaPorMora(int polizaId) =>
            _dalEndoso.ListarPorPoliza(polizaId).FirstOrDefault(e => e.TipoEndoso == TipoEndoso.Suspender && !e.Revertido)?.Motivo == BO_Cuota.MotivoMora;

        // Hay algo para deshacer en esta poliza con este invoker: el ultimo comando
        // del historial tiene que ser el ULTIMO endoso no revertido de la poliza en
        // la base. Si otro usuario (u otra pestana con otra sesion) endoso despues,
        // deshacer el nuestro pisaria su cambio. Lo usa la GUI para mostrar el boton.
        public bool PuedeDeshacer(int polizaId, PolizaCommandInvoker invoker)
        {
            if (invoker?.Ultimo == null || invoker.PolizaId != polizaId) return false;
            return EsElUltimoEndoso(invoker, _dalEndoso.UltimoNoRevertido(polizaId));
        }

        // El ultimo comando del invoker corresponde al ultimo endoso no revertido de
        // la base: mismo Id, poliza y tipo y, si se pudo releer al registrarlo, misma
        // fecha. Con el Id solo, un restore de un backup anterior podia hacer que el
        // numero apuntara a OTRO endoso y se deshiciera un cambio ajeno.
        private static bool EsElUltimoEndoso(PolizaCommandInvoker invoker, EndosoPoliza ultimoEnBase)
        {
            var comando = invoker.Ultimo;
            if (comando == null || !comando.EndosoId.HasValue || ultimoEnBase == null) return false;
            if (ultimoEnBase.Id != comando.EndosoId.Value || ultimoEnBase.PolizaId != invoker.PolizaId
                || ultimoEnBase.TipoEndoso != comando.TipoEndoso) return false;
            var registrado = invoker.EndosoDelUltimo;
            return registrado == null || registrado.FechaEndoso == ultimoEnBase.FechaEndoso;
        }

        // Deshace el ultimo endoso ejecutado con este invoker. Mismo esquema que
        // EjecutarEndoso: una UnidadDeTrabajo con el lock de integridad de
        // Poliza/PolizaVersion tomado ANTES de leer y escribir (serializa contra
        // endosos y otras reversiones de la misma poliza), DVH de la poliza + DVV,
        // y una revision inmutable nueva en PolizaVersion (append-only: la reversion
        // no borra historia, la agrega). El endoso revertido queda marcado
        // (EndosoPoliza.Revertido/FechaReversion) por el Deshacer() del comando.
        public IPolizaCommand DeshacerUltimoEndoso(int polizaId, PolizaCommandInvoker invoker, string versionLeida = null)
        {
            ExigirPatente(CodigoPatente.EndosarPoliza);
            // Sin invoker (sesion nueva o vencida) no hay historial: nada que deshacer.
            if (invoker == null || !invoker.TieneComandosParaDeshacer)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_NADA_PARA_DESHACER"));
            if (invoker.PolizaId != polizaId)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_INVOKER"));
            if (_dal.ObtenerPorId(polizaId, incluirRelaciones: false) == null)
                throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));

            IPolizaCommand deshecho;
            Poliza poliza;
            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
                ExigirVersion(polizaId, versionLeida);
                // Releida con el lock tomado (y con vehiculos: los comandos de flota los usan).
                poliza = _dal.ObtenerPorId(polizaId);
                if (poliza == null) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));
                var primaAntes = poliza.Prima;

                // Solo el ultimo endoso no revertido. Se controla aca, con el lock, y
                // no solo al mostrar el boton: entre el render y el clic otro usuario
                // pudo endosar o revertir.
                if (!EsElUltimoEndoso(invoker, _dalEndoso.UltimoNoRevertido(polizaId)))
                    throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_DESHACER_NO_ULTIMO"));

                // Deshace sin sacarlo de la pila: si algo de aca abajo falla, el
                // rollback deja todo como estaba y el comando se puede reintentar.
                deshecho = invoker.DeshacerUltimo(poliza);

                poliza.DVH = VerificadorIntegridad.SellarPoliza(polizaId);

                // Ajuste de la revision: el inverso del endoso. La renovacion no cambia
                // la prima anual (cobro el periodo agregado): revertirla devuelve ese
                // periodo. El resto, la diferencia de prima prorrateada como un endoso.
                var vigencia = DateTime.Today;
                var ajuste = deshecho is RenovarPolizaCommand renovacion
                    ? -PrimaDelPeriodo(poliza.Prima, renovacion.Meses)
                    : CalcularAjusteProrrateado(poliza, primaAntes, poliza.Prima, vigencia);
                // La revision apunta al endoso que revierte (EndosoId) para la traza.
                GuardarVersion(poliza, deshecho.TipoEndoso, deshecho.EndosoId, null, vigencia, ajuste,
                    Textos.T("ENDOSO_MOTIVO_REVERSION", deshecho.Descripcion));

                uow.Confirmar();
            }

            // Fuera de la pila recien con la transaccion confirmada.
            invoker.QuitarUltimo(deshecho);

            BO_Bitacora.Log(TipoEventoBitacora.Endoso, "Poliza",
                $"Reversión de endoso {deshecho.GetType().Name} (endoso #{deshecho.EndosoId}) en Póliza #{polizaId}: " +
                $"póliza={poliza.NumeroPoliza} estado={poliza.Estado}",
                SeveridadBitacora.Warning);
            return deshecho;
        }

        // Atajos por tipo de endoso. Con invoker el endoso se puede deshacer despues;
        // sin el es one-shot.

        public void Suspender(int polizaId, string motivo, PolizaCommandInvoker invoker = null, string versionLeida = null)
        {
            ValidacionTexto.ExigirTextoLibre(motivo, "CAMPO_MOTIVO", 300);
            EjecutarEndoso(polizaId, new SuspenderPolizaCommand(motivo), invoker, versionLeida);
        }

        // Con cuotas en mora no se reactiva a mano: el control diario la volveria a suspender.
        public void Reactivar(int polizaId, PolizaCommandInvoker invoker = null, string versionLeida = null)
        {
            ExigirPatente(CodigoPatente.EndosarPoliza);
            if (new BO_Cuota().EstaEnMora(polizaId)) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_REACTIVAR_MORA"));
            EjecutarEndoso(polizaId, new ActivarPolizaCommand(), invoker, versionLeida);
        }

        public void Cancelar(int polizaId, string motivo, PolizaCommandInvoker invoker = null, string versionLeida = null)
        {
            ValidacionTexto.ExigirTextoLibre(motivo, "CAMPO_MOTIVO", 300);
            EjecutarEndoso(polizaId, new CancelarPolizaCommand(motivo), invoker, versionLeida);
        }

        public void Renovar(int polizaId, int meses, PolizaCommandInvoker invoker = null, string versionLeida = null) =>
            EjecutarEndoso(polizaId, new RenovarPolizaCommand(meses), invoker, versionLeida);

        public void CambiarCobertura(int polizaId, int nuevoTipoCoberturaId, PolizaCommandInvoker invoker = null, string versionLeida = null) =>
            EjecutarEndoso(polizaId, new CambiarCoberturaCommand(nuevoTipoCoberturaId), invoker, versionLeida);

        // La prima del vehiculo que se agrega la calcula el sistema con las mismas
        // reglas de la cotizacion (producto, cobertura y factores vigentes de la
        // poliza). Antes la escribia a mano quien hacia el endoso.
        public void AltaVehiculoFlota(int polizaId, int vehiculoId, PolizaCommandInvoker invoker = null, string versionLeida = null)
        {
            ExigirPatente(CodigoPatente.EndosarPoliza);   // antes de calcular la prima, que lee datos
            EjecutarEndoso(polizaId, new AltaVehiculoFlotaCommand(vehiculoId, CalcularPrimaAltaVehiculo(polizaId, vehiculoId)), invoker, versionLeida);
        }

        public decimal CalcularPrimaAltaVehiculo(int polizaId, int vehiculoId)
        {
            var poliza = _dal.ObtenerPorId(polizaId);
            if (poliza == null) throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));
            var vehiculo = new DAL_Vehiculo().ObtenerPorId(vehiculoId);
            if (vehiculo == null || !vehiculo.Activo) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO"));
            if (poliza.Cliente == null || poliza.Producto == null || poliza.TipoCobertura == null)
                throw new ExcepcionNegocio(Textos.T("ERR_POLIZA_NO_EXISTE"));
            BO_Cotizacion.ValidarVehiculoParaProducto(vehiculo, poliza.Producto);
            var primaSinDescuentos = new BO_Cotizacion().CalcularPrimaVehiculo(poliza.Cliente, vehiculo, poliza.Producto, poliza.TipoCobertura);
            // Prima NETA, como el resto de la flota (ver PolizaBuilder.ConVehiculosDe): el
            // vehiculo que se suma lleva la misma proporcion de descuento que la
            // cotizacion de origen. Asi lo que suma el alta es lo mismo que despues
            // resta la baja.
            var cotizacion = _dalCot.ObtenerPorId(poliza.CotizacionId, incluirRelaciones: false);
            return Math.Round(primaSinDescuentos * PolizaBuilder.FactorNeto(cotizacion), 2);
        }

        // ========== Vigencia ==========

        // La prima que se guarda es ANUAL. Lo que cuesta un periodo de N meses es
        // su proporcion: una poliza de 6 meses sale la mitad que una de 12.
        public static decimal PrimaDelPeriodo(decimal primaAnual, int meses) =>
            Math.Round(primaAnual * meses / 12m, 2);

        public static int MesesDeVigencia(Poliza p)
        {
            var meses = (p.FechaFin.Year - p.FechaInicio.Year) * 12 + (p.FechaFin.Month - p.FechaInicio.Month);
            if (p.FechaFin.Day < p.FechaInicio.Day) meses--;
            return Math.Max(1, meses);
        }

        // Ningun proceso pasa las polizas a "Vencida": el estado guardado sigue
        // siendo Vigente/Renovada/Suspendida aunque la fecha de fin ya paso. Se
        // resuelve al leer (igual que las cotizaciones vencidas).
        public static bool EstaVencida(Poliza p) =>
            p != null && p.FechaFin.Date < DateTime.Today &&
            (p.Estado == EstadoPoliza.Vigente || p.Estado == EstadoPoliza.Renovada || p.Estado == EstadoPoliza.Suspendida);

        public static EstadoPoliza EstadoEfectivo(Poliza p) => EstaVencida(p) ? EstadoPoliza.Vencida : p.Estado;

        public void BajaVehiculoFlota(int polizaId, int polizaVehiculoId, string motivo, PolizaCommandInvoker invoker = null, string versionLeida = null) =>
            EjecutarEndoso(polizaId, new BajaVehiculoFlotaCommand(polizaVehiculoId, motivo), invoker, versionLeida);

        public List<EndosoPoliza> ListarEndosos(int polizaId) => _dalEndoso.ListarPorPoliza(polizaId);

        public List<PolizaVersion> ListarVersiones(int polizaId) => _dalVersion.ListarPorPoliza(polizaId);

        // ========== Versionado (helpers) ==========

        // Inserta una version inmutable (snapshot) del estado actual del head.
        // Re-lee el head con relaciones para reflejar la verdad persistida (incl. vehiculos).
        private void GuardarVersion(Poliza head, TipoEndoso tipo, int? endosoId, string numeroEndoso,
                                    DateTime vigencia, decimal primaAjuste, string motivo)
        {
            var actual = _dal.ObtenerPorId(head.Id, incluirRelaciones: true) ?? head;
            var rev = _dalVersion.ProximaRevision(head.Id);
            var version = new PolizaVersion
            {
                PolizaId = head.Id,
                NumeroRevision = rev,
                NumeroEndoso = numeroEndoso ?? ("E" + rev.ToString("000")),
                EndosoId = endosoId,
                TipoEndoso = tipo,
                FechaVigencia = vigencia,
                TipoCoberturaId = actual.TipoCoberturaId,
                Prima = actual.Prima,
                PrimaAjuste = primaAjuste,
                Estado = actual.Estado,
                FechaInicio = actual.FechaInicio,
                FechaFin = actual.FechaFin,
                SnapshotVehiculos = CapturarVehiculos(actual),
                Motivo = motivo,
                EmitidoPor = Auditoria.UsuarioActual()
            };
            _dalVersion.Alta(version);
            // Sobre la fila guardada: el motivo y el snapshot entran al DVH tal como
            // vuelven de la base (el motivo, descifrado), ver SellarPolizaVersion.
            version.DVH = VerificadorIntegridad.SellarPolizaVersion(version.Id);
        }

        // Prima diferencial prorrateada por los dias que restan de vigencia.
        // Si el endoso no cambia la prima (suspender/activar/cancelar), el ajuste es 0.
        // La prima es ANUAL (ver PrimaDelPeriodo): la diferencia se prorratea sobre el
        // anio (365 dias), no sobre los dias de vigencia de la poliza. Antes, en una
        // poliza de 6 meses con 3 por delante se cobraba la mitad de la diferencia
        // anual (3 de 6 meses) en vez de un cuarto (3 de 12).
        private const decimal DiasPorAnio = 365m;

        private static decimal CalcularAjusteProrrateado(Poliza p, decimal primaAntes, decimal primaDespues, DateTime vigencia)
        {
            var diff = primaDespues - primaAntes;
            if (diff == 0m) return 0m;
            var totalDias = Math.Max(0, (p.FechaFin - p.FechaInicio).Days);
            var restantes = (p.FechaFin - vigencia).Days;
            if (restantes < 0) restantes = 0;
            if (restantes > totalDias) restantes = totalDias;
            return Math.Round(diff * restantes / DiasPorAnio, 2);
        }

        // Snapshot textual de vehiculos activos: "AB123CD:40000.00;EF456GH:80000.00".
        private static string CapturarVehiculos(Poliza p)
        {
            if (p.Vehiculos == null) return null;
            var partes = p.Vehiculos
                .Where(pv => !pv.FechaBaja.HasValue)
                .Select(pv => (pv.Vehiculo?.Patente ?? ("veh#" + pv.VehiculoId)) + ":" +
                              pv.PrimaVehiculo.ToString("0.00", CultureInfo.InvariantCulture));
            return string.Join(";", partes);
        }
    }
}
