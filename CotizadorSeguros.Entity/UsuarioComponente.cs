namespace CotizadorSeguros.Entity
{
    // Asignacion de un componente (familia o patente suelta) a un usuario. Es
    // una fila de UsuarioComponente y lleva DVH propio: sin el, auto-asignarse
    // la familia Webmaster seria un INSERT que el verificador no ve.
    public class UsuarioComponente
    {
        public int UsuarioId { get; set; }
        public int ComponenteId { get; set; }
        public string DVH { get; set; }

        public string ClaveOrden => UsuarioId.ToString("D10") + "-" + ComponenteId.ToString("D10");

        public override string ToString() => $"Usuario #{UsuarioId} -> Componente #{ComponenteId}";
    }
}
