namespace CotizadorSeguros.Entity
{
    // Arista del composite: que componente cuelga de que familia. Es una fila
    // de la tabla FamiliaHijo y lleva DVH propio, porque un INSERT directo aca
    // cambia los permisos efectivos de todos los usuarios de esa familia.
    public class FamiliaHijo
    {
        public int FamiliaId { get; set; }
        public int HijoId { get; set; }
        public string DVH { get; set; }

        // Clave estable para ordenar la tabla igual en memoria y en SQL
        // (ORDER BY FamiliaId, HijoId) al verificar el DVV agregado.
        public string ClaveOrden => FamiliaId.ToString("D10") + "-" + HijoId.ToString("D10");

        public override string ToString() => $"Familia #{FamiliaId} -> Componente #{HijoId}";
    }
}
