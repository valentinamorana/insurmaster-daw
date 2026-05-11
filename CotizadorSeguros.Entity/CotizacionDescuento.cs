namespace CotizadorSeguros.Entity
{
    public class CotizacionDescuento
    {
        public int Id { get; set; }
        public int CotizacionId { get; set; }
        public int DescuentoId { get; set; }
        public Descuento Descuento { get; set; }
        public decimal MontoAplicado { get; set; }
    }
}
