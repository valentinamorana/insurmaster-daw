using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public interface ICalculadorDescuento
    {
        Descuento Descuento { get; }
        decimal Calcular(decimal primaBase);
        bool EsAplicable(decimal primaBase, Cliente cliente, int cantidadVehiculos);
        string Descripcion();
    }
}
