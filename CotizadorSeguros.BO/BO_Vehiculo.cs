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

        public Vehiculo ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        public int Alta(Vehiculo v)
        {
            Validar(v);
            if (_dal.ObtenerPorPatente(v.Patente) != null)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_DUPLICADA"));
            Auditoria.AsignarCreacion(v);
            // Alta + DVH + DVV atomicos y serializados por tabla (ver
            // VerificadorIntegridad.EscribirProtegido).
            var id = VerificadorIntegridad.EscribirProtegido(() =>
            {
                var nuevoId = _dal.Alta(v);
                VerificadorIntegridad.SellarVehiculo(nuevoId);
                return nuevoId;
            }, VerificadorIntegridad.TablaVehiculo);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            BO_Bitacora.LogAlta("Vehiculo",
                $"Alta Vehiculo #{id} {v.Patente} {v.Marca} {v.Modelo} ({v.AnioFabricacion}) cliente={v.ClienteId} valor={v.ValorMercado:C0}");
            return id;
        }

        public void Modificar(Vehiculo v)
        {
            Validar(v);
            Auditoria.AsignarModificacion(v);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Modificar(v);
                // Sobre lo guardado: el UPDATE no escribe Activo, que entra en el DVH.
                VerificadorIntegridad.SellarVehiculo(v.Id);
            }, VerificadorIntegridad.TablaVehiculo);
            BO_Bitacora.LogModificacion("Vehiculo",
                $"Modificacion Vehiculo #{v.Id} {v.Patente} valor={v.ValorMercado:C0}");
        }

        public void Baja(int id)
        {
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
            BO_Bitacora.LogBaja("Vehiculo", $"Baja Vehiculo #{id} {v.Patente}");
        }

        private static void Validar(Vehiculo v)
        {
            if (string.IsNullOrWhiteSpace(v.Patente)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE"));
            if (!FormatoPatente.IsMatch(v.Patente.Trim())) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_PATENTE_FORMATO"));
            if (string.IsNullOrWhiteSpace(v.Marca)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_MARCA"));
            if (string.IsNullOrWhiteSpace(v.Modelo)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_MODELO"));
            if (v.AnioFabricacion < 1950 || v.AnioFabricacion > DateTime.Now.Year + 1)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_ANIO"));
            if (v.ClienteId <= 0) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_CLIENTE"));
            if (!v.ValorMercado.HasValue || v.ValorMercado.Value <= 0)
                throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_VALOR"));
            v.ValorAsegurado = v.ValorMercado;
        }
    }
}
