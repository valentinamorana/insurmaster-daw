using System;

namespace CotizadorSeguros.DAL
{
    // Se rechaza una escritura sobre una tabla protegida porque su DVV guardado ya no
    // corresponde a los DVH guardados: alguien borro, agrego o cambio filas por fuera
    // de la app. Escribir recalcularia el DVV completo y taparia esa diferencia; asi
    // la escritura no se hace y la verificacion la sigue informando hasta que el
    // webmaster restaure un backup (o recalcule, si decide aprobar el cambio).
    [Serializable]
    public class IntegridadComprometidaException : Exception
    {
        public string Tabla { get; }

        public IntegridadComprometidaException(string tabla)
            : base("Escritura rechazada: el DVV de la tabla " + tabla + " no corresponde a sus filas (la integridad esta comprometida).")
        {
            Tabla = tabla;
        }

        protected IntegridadComprometidaException(System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context)
        {
            Tabla = info.GetString(nameof(Tabla));
        }

        public override void GetObjectData(System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(Tabla), Tabla);
        }
    }
}
