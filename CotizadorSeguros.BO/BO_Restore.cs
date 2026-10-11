using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Restore
    {
        private readonly DAL_Restore _dal = new DAL_Restore();

        public void RestaurarFull(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_RUTA"));

            if (!_dal.EsBackupFullValido(path))
                throw new ExcepcionNegocio(Textos.T("ERR_RESTORE_BACKUP_DESCONOCIDO"));

            _dal.RestaurarFull(path);

            // Operacion destructiva: se reemplazo toda la base. El log queda sobre la
            // BD ya restaurada, que es el estado final correcto.
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Restore",
                $"Restore Full ejecutado por webmaster desde {path}",
                SeveridadBitacora.Critical);
        }
    }
}
