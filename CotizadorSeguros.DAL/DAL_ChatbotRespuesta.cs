using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Respuestas del asistente de ayuda (RF-04). Tabla sellada con DVH generico.
    public class DAL_ChatbotRespuesta : BaseDAL
    {
        private const string Tabla = "ChatbotRespuesta";
        public const int MaxLargoPalabras = 400;
        public const int MaxLargoClave = 100;
        public const int MaxLargoPatente = 50;

        public List<ChatbotRespuesta> Listar(bool incluirInactivas)
        {
            var tabla = Leer("SELECT Id, PalabrasClave, Pregunta, Respuesta, PatenteRequerida, Activo FROM ChatbotRespuesta "
                           + (incluirInactivas ? "" : "WHERE Activo = 1 ") + "ORDER BY Id");
            var lista = new List<ChatbotRespuesta>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public ChatbotRespuesta ObtenerPorId(int id)
        {
            var tabla = Leer("SELECT Id, PalabrasClave, Pregunta, Respuesta, PatenteRequerida, Activo FROM ChatbotRespuesta WHERE Id = @Id",
                new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Contar() => Convert.ToInt32(EscribirEscalar("SELECT COUNT(*) FROM ChatbotRespuesta"));

        public int Alta(ChatbotRespuesta r) => EscribirSellado(Tabla, () =>
        {
            var id = (int)EscribirEscalar(@"
                INSERT INTO ChatbotRespuesta (PalabrasClave, Pregunta, Respuesta, PatenteRequerida, Activo)
                OUTPUT INSERTED.Id
                VALUES (@Palabras, @Pregunta, @Respuesta, @Patente, @Activo)", Parametros(r));
            r.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void Modificar(ChatbotRespuesta r) => EscribirSellado(Tabla, () =>
        {
            var p = new List<System.Data.SqlClient.SqlParameter>(Parametros(r)) { Parametro("@Id", r.Id) };
            Escribir(@"
                UPDATE ChatbotRespuesta SET PalabrasClave = @Palabras, Pregunta = @Pregunta, Respuesta = @Respuesta,
                       PatenteRequerida = @Patente, Activo = @Activo
                WHERE Id = @Id", p);
            SellarFila(Tabla, r.Id);
        });

        private static System.Data.SqlClient.SqlParameter[] Parametros(ChatbotRespuesta r) => new[]
        {
            Parametro("@Palabras", r.PalabrasClave ?? "", SqlDbType.NVarChar, MaxLargoPalabras),
            Parametro("@Pregunta", r.Pregunta, SqlDbType.NVarChar, MaxLargoClave),
            Parametro("@Respuesta", r.Respuesta, SqlDbType.NVarChar, MaxLargoClave),
            Parametro("@Patente", (object)r.PatenteRequerida ?? DBNull.Value, SqlDbType.NVarChar, MaxLargoPatente),
            Parametro("@Activo", r.Activo)
        };

        private static ChatbotRespuesta Mapear(DataRow r) => new ChatbotRespuesta
        {
            Id = (int)r["Id"],
            PalabrasClave = r["PalabrasClave"] as string,
            Pregunta = r["Pregunta"] as string,
            Respuesta = r["Respuesta"] as string,
            PatenteRequerida = r["PatenteRequerida"] as string,
            Activo = Convert.ToBoolean(r["Activo"])
        };
    }
}
