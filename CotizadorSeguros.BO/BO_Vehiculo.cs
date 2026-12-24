using System;
using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Vehiculo
    {
        private readonly DAL_Vehiculo _dal = new DAL_Vehiculo();

        // Autos: AB123CD (Mercosur) y ABC123. Motos: A123BCD (Mercosur) y 123ABC.
        // Las de moto faltaban: el sistema vende un producto de motos pero no
        // dejaba cargar una moto con patente actual.
        // Formatos validos: auto anterior (ABC123), auto Mercosur (AB123CD),
        // moto anterior (123ABC) y moto Mercosur (A123BCD).
        public const string PatronPatente = @"^([A-Za-z]{3}[0-9]{3}|[A-Za-z]{2}[0-9]{3}[A-Za-z]{2}|[0-9]{3}[A-Za-z]{3}|[A-Za-z][0-9]{3}[A-Za-z]{3})$";
        private static readonly System.Text.RegularExpressions.Regex FormatoPatente =
            new System.Text.RegularExpressions.Regex(PatronPatente);

        public List<Vehiculo> ListarPorCliente(int clienteId) => _dal.ListarPorCliente(clienteId);

        // Vehiculos para elegir al cotizar (Cotizar.aspx y VehiculosCliente.ashx, A-02).
        // La pagina ya exige COTIZAR; la BO lo repite (defensa en profundidad). Solo
        // los activos del cliente pedido: el filtro de la DAL se repite aca para que
        // un cambio en la consulta no devuelva vehiculos ajenos.
        public List<Vehiculo> ListarParaCotizar(int clienteId)
        {
            BO_Usuario.ExigirPatente(BO_Cotizacion.PatenteCotizar);
            if (clienteId <= 0) return new List<Vehiculo>();
            var cliente = new DAL_Cliente().ObtenerPorId(clienteId);
            if (cliente == null || !cliente.Activo) return new List<Vehiculo>();
            return _dal.ListarPorCliente(clienteId).FindAll(v => v.ClienteId == clienteId && v.Activo);
        }

        // Texto de cada opcion al elegir vehiculos: el mismo en el postback y en AJAX.
        public static string TextoParaElegir(Vehiculo v) =>
            $"{v.Patente} - {v.Marca} {v.Modelo} ({v.AnioFabricacion}, {SujetoIdioma.Actual.TraducirCodigo("TIPOVEHICULO_", v.TipoVehiculo)})";

        public Vehiculo ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        // Auditoria A-04: la pagina ya controla la patente; la BO la repite.
        public const string PatenteAbm = CodigoPatente.AbmVehiculo;

        public int Alta(Vehiculo v)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            return AltaSinControlDePermiso(v);
        }

        // Solo para la semilla y los datos de demo, que dan de alta sin sesion.
        internal int AltaSinControlDePermiso(Vehiculo v)
        {
            Validar(v);
            // La pantalla se puede abrir con el id de un cliente dado de baja en la URL.
            var cliente = new DAL_Cliente().ObtenerPorId(v.ClienteId);
            if (cliente == null || !cliente.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_CLIENTE"));
            var anterior = _dal.ObtenerPorPatente(v.Patente);
            if (anterior != null && anterior.Activo)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_DUPLICADA"));
            // La patente de un vehiculo dado de baja quedaba "ya registrada" para siempre:
            // no se podia volver a cargar ni pasar a otro cliente si se vendia. Se
            // reactiva el mismo registro con los datos nuevos, como con los clientes.
            if (anterior != null) return Reactivar(anterior.Id, v);
            Auditoria.AsignarCreacion(v);
            // Alta + DVH + DVV atomicos y serializados por tabla (ver
            // VerificadorIntegridad.EscribirProtegido).
            var id = VerificadorIntegridad.EscribirProtegido(() =>
            {
                var nuevoId = ControlarPatente(() => _dal.Alta(v));
                VerificadorIntegridad.SellarVehiculo(nuevoId);
                return nuevoId;
            }, VerificadorIntegridad.TablaVehiculo);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            BO_Bitacora.LogAlta("Vehiculo",
                $"Alta Vehículo #{id} {v.Patente} {v.Marca} {v.Modelo} ({v.AnioFabricacion}) cliente={v.ClienteId} valor={v.ValorMercado:C0}");
            return id;
        }

        public void Modificar(Vehiculo v, string versionLeida = null)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            Validar(v);
            var mismaPatente = _dal.ObtenerPorPatente(v.Patente);
            if (mismaPatente != null && mismaPatente.Id != v.Id)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_DUPLICADA"));
            // Un producto de autos no cubre motos (y al reves): con una poliza en curso el
            // vehiculo no puede pasar de un tipo al otro.
            var guardado = _dal.ObtenerPorId(v.Id);
            // Una pestana abierta antes de la baja (del vehiculo o de su cliente) no
            // puede seguir editando: antes decia "guardado" sobre un registro dado de baja.
            if (guardado == null || !guardado.Activo) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_INACTIVO"));
            Concurrencia.Exigir(guardado, versionLeida);
            // El cliente actual y, si se lo pasa a otro, tambien el nuevo.
            foreach (var clienteId in new[] { guardado.ClienteId, v.ClienteId })
            {
                var cliente = new DAL_Cliente().ObtenerPorId(clienteId);
                if (cliente == null || !cliente.Activo) throw new ExcepcionNegocio(Textos.T("ERR_COTIZACION_CLIENTE"));
            }
            if (EsMoto(guardado) != EsMoto(v))
            {
                var poliza = new DAL_Poliza().PolizaVigenteConVehiculo(v.Id);
                if (poliza != null) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_TIPO_ASEGURADO", poliza));
            }
            Auditoria.AsignarModificacion(v);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                // Se repite con el lock tomado (ver BO_Cliente.Modificar).
                Concurrencia.Exigir(_dal.ObtenerPorId(v.Id), versionLeida);
                ControlarPatente(() => { _dal.Modificar(v); return 0; });
                // Sobre lo guardado: el UPDATE no escribe Activo, que entra en el DVH.
                VerificadorIntegridad.SellarVehiculo(v.Id);
            }, VerificadorIntegridad.TablaVehiculo);
            BO_Bitacora.LogModificacion("Vehiculo",
                $"Modificación Vehículo #{v.Id} {v.Patente} valor={v.ValorMercado:C0}");
        }

        private int Reactivar(int id, Vehiculo v)
        {
            v.Id = id;
            v.Activo = true;
            Auditoria.AsignarModificacion(v);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Reactivar(id);
                _dal.Modificar(v);
                VerificadorIntegridad.SellarVehiculo(id);
            }, VerificadorIntegridad.TablaVehiculo);
            BO_Bitacora.LogAlta("Vehiculo", $"Reactivación Vehículo #{id} {v.Patente} cliente={v.ClienteId}");
            return id;
        }

        private static bool EsMoto(Vehiculo v) =>
            string.Equals(v.TipoVehiculo, "MOTO", StringComparison.OrdinalIgnoreCase);

        // Respaldo del control previo: si dos altas se cruzan, la segunda la rechaza el
        // UNIQUE de la patente.
        private static T ControlarPatente<T>(Func<T> escritura)
        {
            try { return escritura(); }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_DUPLICADA"));
            }
        }

        public void Baja(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            var v = _dal.ObtenerPorId(id);
            if (v == null) return;
            // Un vehiculo con cobertura en curso no se da de baja: primero se lo saca
            // de la poliza (endoso de baja) o se cancela la poliza.
            var poliza = new DAL_Poliza().PolizaVigenteConVehiculo(id);
            if (poliza != null) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_BAJA_ASEGURADO", v.Patente, poliza));
            v.Activo = false;
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Baja(id, Auditoria.UsuarioActual(), v.DVH);
                VerificadorIntegridad.SellarVehiculo(id);
            }, VerificadorIntegridad.TablaVehiculo);
            BO_Bitacora.LogBaja("Vehiculo", $"Baja Vehículo #{id} {v.Patente}");
        }

        private static void Validar(Vehiculo v)
        {
            if (string.IsNullOrWhiteSpace(v.Patente)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE"));
            if (!FormatoPatente.IsMatch(v.Patente.Trim())) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_FORMATO"));
            if (string.IsNullOrWhiteSpace(v.Marca)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_MARCA"));
            if (string.IsNullOrWhiteSpace(v.Modelo)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_MODELO"));
            ValidacionTexto.ExigirNombre(v.Marca, "CAMPO_MARCA", 2, 50, admiteSoloNumeros: true);
            ValidacionTexto.ExigirNombre(v.Modelo, "CAMPO_MODELO", 1, 50, admiteSoloNumeros: true);
            if (v.AnioFabricacion < 1950 || v.AnioFabricacion > DateTime.Now.Year + 1)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_ANIO"));
            if (v.ClienteId <= 0) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_CLIENTE"));
            if (!v.ValorMercado.HasValue || Math.Round(v.ValorMercado.Value, 2) <= 0)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_VALOR"));
            v.ValorAsegurado = v.ValorMercado;
        }
    }
}
