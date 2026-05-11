using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public interface IPolizaCommand
    {
        TipoEndoso TipoEndoso { get; }
        string Descripcion { get; }
        int? EndosoId { get; }
        void Ejecutar(Poliza poliza);
        void Deshacer(Poliza poliza);
    }
}
