using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public interface ICalculadorDescuento
    {
        Descuento Descuento { get; }
        decimal Calcular(decimal primaBase);
        // Recibe los vehiculos cotizados (no solo la cantidad) para que las reglas que
        // miran el vehiculo (VEHICULO_NUEVO) se puedan evaluar.
        bool EsAplicable(decimal primaBase, Cliente cliente, IReadOnlyList<Vehiculo> vehiculos);
        string Descripcion();
    }
}
