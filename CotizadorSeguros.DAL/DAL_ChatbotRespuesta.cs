using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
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

        // Agrega las respuestas de fabrica cuya clave de pregunta no esta en la tabla, todas
        // juntas o ninguna, y devuelve las claves agregadas. Antes controla, con la tabla
        // bloqueada, que cada fila y el DVV coincidan con lo guardado: sellar encima de una
        // tabla adulterada taparia el cambio. Si no coinciden (o falta el DVV) devuelve null
        // y no escribe nada. Una tabla nueva ya tiene su DVV (SembrarDvvTablasVacias).
        public List<string> AgregarFaltantes(IEnumerable<ChatbotRespuesta> fabrica)
        {
            Func<List<ChatbotRespuesta>> faltantes = () =>
            {
                var claves = new HashSet<string>(Listar(incluirInactivas: true).Select(r => r.Pregunta), StringComparer.OrdinalIgnoreCase);
                return fabrica.Where(r => !claves.Contains(r.Pregunta)).ToList();
            };
            if (faltantes().Count == 0) return new List<string>();   // lo normal: ni bloquea ni recorre la tabla

            return EscribirSellado(Tabla, () =>
            {
                var integridad = new DAL_DigitoVerificador();
                var filas = integridad.ListarFilas(Tabla);
                if (filas.Any(f => f.DvhGuardado != f.DvhCalculado)
                    || integridad.ObtenerDVV(Tabla) != DigitoVerificadorFila.DvvEncadenado(filas.Select(f => f.DvhGuardado)))
                    return null;

                var nuevas = faltantes();
                foreach (var r in nuevas) Alta(r);
                return nuevas.Select(r => r.Pregunta).ToList();
            });
        }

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
