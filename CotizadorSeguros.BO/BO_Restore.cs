using System;
using System.Data.SqlClient;
using System.Diagnostics;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Restore
    {
        private readonly DAL_Restore _dal = new DAL_Restore();

        public void RestaurarFull(string path)
        {
            // Defensa en profundidad: la pagina ya lo restringe, pero la BO exige
            // WEBMASTER verificado contra los DVH (con la integridad comprometida el
            // arbol de la base puede ser lo adulterado; ver BO_Usuario).
            BO_Usuario.ExigirWebmasterConfiable("restore");

            if (string.IsNullOrWhiteSpace(path))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_RUTA"));

            if (!_dal.EsBackupFullValido(path))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_BACKUP_DESCONOCIDO"));

            ExigirEsquemaCompatible(_dal.EsquemaDelBackup(path));

            _dal.RestaurarFull(path);

            DespuesDelRestore();

            // Operacion destructiva: se reemplazo toda la base. El log queda sobre la
            // BD ya restaurada, que es el estado final correcto.
            var evento = BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Restore",
                $"Restore Full ejecutado por webmaster desde {path}",
                SeveridadBitacora.Critical);
            // RF-06: un restore reemplaza la base entera; queda como incidencia para seguirlo.
            BO_Incidencia.RegistrarAutomatica(TipoIncidencia.Disponibilidad, BO_Incidencia.FuenteRestore, SeveridadBitacora.Warning,
                "INCIDENCIA_TIT_RESTORE", $"Restore Full desde {path}", evento);

            // Se re-verifica con la base nueva (y despues del log, que escribe en la
            // bitacora sellada): sin esto el sistema seguia en mantenimiento, o fuera
            // de el, segun la verificacion de la base anterior hasta que venciera.
            VerificadorIntegridad.Verificar();
        }

        // M-01: un backup anterior al script 014 trae Cliente con la columna que se quito y no
        // trae Siniestro: la aplicacion quedaria sin poder leer clientes. Se rechaza sin tocar
        // la base actual. Lo mismo con las tablas de los scripts siguientes (DAL_Backup.EsquemaActual).
        internal static void ExigirEsquemaCompatible(string esquema)
        {
            if (!int.TryParse(esquema, out var version))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_ESQUEMA_DESCONOCIDO"));
            if (version < int.Parse(DAL_Backup.EsquemaActual))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_ESQUEMA", DAL_Backup.EsquemaActual));
        }

        // La base restaurada es otra: lo que el proceso tenia en memoria sobre la
        // anterior queda viejo, y un backup de antes de una migracion no trae lo que
        // el arranque agrega (DatosSemilla.Inicializar), que no se vuelve a correr.
        private static void DespuesDelRestore()
        {
            // Permisos cacheados en las sesiones abiertas: se recargan en el proximo
            // request (el arbol de seguridad restaurado puede ser distinto).
            VersionSeguridad.Marcar();

            // Un backup anterior al 018 no trae Usuario.DebeCambiarClave, y la DAL la lee
            // en cada consulta de usuarios (incluido el login que sigue).
            DatosSemilla.AsegurarColumnaCambioClave("Restore");

            // Un backup viejo trae el DVV en NVARCHAR(64) y en el formato anterior:
            // hasta reiniciar la app, sellar una tabla fallaba ("would be truncated").
            var configuracion = DAL_Configuracion.ResultadoAsegurar.SinCambios;
            try
            {
                var migracion = new DAL_MigracionCifrado();
                migracion.AmpliarColumnaDvv();
                // Tabla de parametros: un backup anterior al 011 la trae sin DVH, y uno
                // anterior a la tabla no la trae. Queda sellada antes de que la recorra
                // cualquier paso que trata a las tablas selladas.
                configuracion = new DAL_Configuracion().AsegurarTabla();
                migracion.ConvertirDvvEncadenado();
                // Un backup anterior a este control no trae el DVV de las tablas vacias.
                new DAL_DigitoVerificador().SembrarDvvTablasVacias();
            }
            catch (Exception ex) when (ex is SqlException || ex is IntegridadComprometidaException)
            {
                Trace.TraceWarning("[Restore] no se pudo actualizar el formato del DVV: " + ex.Message);
            }
            // En la bitacora recien con el DVV en el formato nuevo.
            DatosSemilla.RegistrarConfiguracionAsegurada(configuracion, "Restore");

            // Un backup anterior al formato 2 del DVH de Poliza/PolizaVersion lo trae
            // sellado con el formato viejo: se migra (si esta intacto) antes de la
            // verificacion que hace RestaurarFull, si no el sistema quedaba en
            // mantenimiento con todas las polizas "adulteradas".
            DatosSemilla.MigrarFormatoDvhPoliza("Restore");
            DatosSemilla.AsegurarChecksPoliza("Restore");
            DatosSemilla.SincronizarEstadoPago("Restore");

            // Indice unico Poliza(CotizacionId): misma migracion que hace
            // DatosSemilla.AsegurarCotizacionUnicaPorPoliza al arrancar.
            try
            {
                var resultado = new DAL_Poliza().AsegurarIndiceCotizacionUnica();
                if (resultado == 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        "Restore: índice único " + DAL_Poliza.IndiceCotizacionUnica + " creado (una póliza por cotización)",
                        SeveridadBitacora.Info);
                else if (resultado > 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        $"Restore: no se creó el índice único {DAL_Poliza.IndiceCotizacionUnica}: " +
                        $"{resultado} cotizaciones tienen más de una póliza activa. Dar de baja (Activo = 0) la póliza sobrante de cada una, recalcular el dígito verificador desde Mantenimiento (el cambio hecho por SQL aparece como modificación externa) y reiniciar.",
                        SeveridadBitacora.Warning);
            }
            catch (Exception ex) when (ex is SqlException || ex is IntegridadComprometidaException)
            {
                Trace.TraceWarning("[Restore] no se pudo asegurar el indice " + DAL_Poliza.IndiceCotizacionUnica + ": " + ex.Message);
            }
        }
    }
}
