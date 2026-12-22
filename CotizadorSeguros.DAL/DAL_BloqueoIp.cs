using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    // Bloqueos de IP por actividad sospechosa (RF-03). Tabla sellada con DVH generico.
    // Se busca por IpHash (dbo.fn_HashIp); la IP va cifrada para mostrarla al webmaster.
    public class DAL_BloqueoIp : BaseDAL
    {
        private const string Tabla = "BloqueoIp";

        // Si la IP tiene un bloqueo vigente en "ahora".
        public bool EstaBloqueada(string ip, DateTime ahora)
        {
            if (string.IsNullOrEmpty(ip)) return false;
            return Convert.ToInt32(EscribirEscalar(
                "SELECT COUNT(*) FROM BloqueoIp WHERE IpHash = dbo.fn_HashIp(@Ip) AND Hasta > @Ahora",
                new[] { Parametro("@Ip", ip, SqlDbType.NVarChar, 64), Parametro("@Ahora", ahora) })) > 0;
        }

        // Alta del bloqueo, salvo que ya haya uno vigente para la IP (dos intentos en
        // paralelo no abren dos): se controla con el lock de la tabla tomado.
        // Devuelve el Id, o null si ya estaba bloqueada.
        public int? AltaSiNoEstaBloqueada(string ip, DateTime desde, DateTime hasta, string motivo) => EscribirSellado(Tabla, () =>
        {
            if (EstaBloqueada(ip, desde)) return (int?)null;
            var id = (int)EscribirEscalar(@"
                INSERT INTO BloqueoIp (IpHash, Ip, Desde, Hasta, Motivo)
                OUTPUT INSERTED.Id
                VALUES (dbo.fn_HashIp(@Ip), " + Cifrar("@Ip") + ", @Desde, @Hasta, @Motivo)",
                new[]
                {
                    Parametro("@Ip", ip, SqlDbType.NVarChar, 64),
                    Parametro("@Desde", desde),
                    Parametro("@Hasta", hasta),
                    Parametro("@Motivo", motivo ?? "", SqlDbType.NVarChar, 200)
                });
            SellarAlta(Tabla, id);
            return (int?)id;
        });

        // Levanta un bloqueo vigente: Hasta pasa a "ahora". Devuelve false si ya no estaba vigente.
        public bool Levantar(int id, DateTime ahora, int? actor) => EscribirSellado(Tabla, () =>
        {
            var filas = Escribir(@"
                UPDATE BloqueoIp SET Hasta = @Ahora, LevantadoPor = @Actor
                WHERE Id = @Id AND Hasta > @Ahora",
                new[] { Parametro("@Ahora", ahora), Parametro("@Actor", (object)actor ?? DBNull.Value), Parametro("@Id", id) });
            if (filas == 0) return false;
            Sellar(Tabla, "Id = @IdB", Parametro("@IdB", id));
            return true;
        });

        // Los vigentes y los de los ultimos "dias" dias, del mas nuevo al mas viejo.
        public List<BloqueoIp> Listar(DateTime ahora, int dias)
        {
            var tabla = Leer(@"
                SELECT b.Id, " + Descifrar("b.Ip") + @" AS Ip, b.Desde, b.Hasta, b.Motivo, b.LevantadoPor, u.NombreUsuario
                FROM BloqueoIp b LEFT JOIN Usuario u ON u.Id = b.LevantadoPor
                WHERE b.Hasta > @Ahora OR b.Desde >= @Desde
                ORDER BY b.Desde DESC, b.Id DESC",
                new[] { Parametro("@Ahora", ahora), Parametro("@Desde", ahora.AddDays(-dias)) });
            var lista = new List<BloqueoIp>();
            foreach (DataRow r in tabla.Rows)
                lista.Add(new BloqueoIp
                {
                    Id = (int)r["Id"],
                    Ip = r["Ip"] as string,
                    Desde = (DateTime)r["Desde"],
                    Hasta = (DateTime)r["Hasta"],
                    Motivo = r["Motivo"] as string,
                    LevantadoPor = r["LevantadoPor"] == DBNull.Value ? (int?)null : (int)r["LevantadoPor"],
                    NombreLevantadoPor = r["NombreUsuario"] as string
                });
            return lista;
        }

        public int ContarVigentes(DateTime ahora) => Convert.ToInt32(EscribirEscalar(
            "SELECT COUNT(*) FROM BloqueoIp WHERE Hasta > @Ahora", new[] { Parametro("@Ahora", ahora) }));
    }
}
