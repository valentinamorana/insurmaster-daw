using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_EndosoPoliza : BaseDAL
    {
        private const string Tabla = "EndosoPoliza";

        private static readonly string Cols = @"
            Id, PolizaId, TipoEndoso, FechaEndoso, EmitidoPor, " + ColumnaDescifrada("Motivo") + @",
            DatosAnteriores, DatosNuevos, Revertido, FechaReversion";

        public List<EndosoPoliza> ListarPorPoliza(int polizaId)
        {
            var sql = "SELECT " + Cols + " FROM EndosoPoliza WHERE PolizaId = @P ORDER BY FechaEndoso DESC, Id DESC";
            var tabla = Leer(sql, new[] { Parametro("@P", polizaId) });
            var lista = new List<EndosoPoliza>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public EndosoPoliza ObtenerPorId(int id)
        {
            var sql = "SELECT " + Cols + " FROM EndosoPoliza WHERE Id = @Id";
            var tabla = Leer(sql, new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        // Ultimo endoso vigente (no revertido) de la poliza: es el unico que se puede
        // deshacer (BO_Poliza.DeshacerUltimoEndoso). Id como desempate: dos endosos
        // pueden caer en el mismo instante de FechaEndoso.
        public EndosoPoliza UltimoNoRevertido(int polizaId)
        {
            var sql = "SELECT TOP 1 " + Cols + " FROM EndosoPoliza WHERE PolizaId = @P AND Revertido = 0 ORDER BY FechaEndoso DESC, Id DESC";
            var tabla = Leer(sql, new[] { Parametro("@P", polizaId) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        public int Alta(EndosoPoliza e) => EscribirSellado(Tabla, () =>
        {
            var sql = @"
                INSERT INTO EndosoPoliza
                    (PolizaId, TipoEndoso, FechaEndoso, EmitidoPor, Motivo,
                     DatosAnteriores, DatosNuevos, Revertido, FechaReversion)
                OUTPUT INSERTED.Id
                VALUES (@P, @T, @F, @U, " + Cifrar("@M") + ", @DA, @DN, @R, @FR)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@P", e.PolizaId),
                Parametro("@T", e.TipoEndoso.ToString()),
                Parametro("@F", e.FechaEndoso),
                Parametro("@U", (object)e.EmitidoPor ?? DBNull.Value),
                Parametro("@M", (object)e.Motivo ?? DBNull.Value),
                Parametro("@DA", (object)e.DatosAnteriores ?? DBNull.Value),
                Parametro("@DN", (object)e.DatosNuevos ?? DBNull.Value),
                Parametro("@R", e.Revertido),
                Parametro("@FR", (object)e.FechaReversion ?? DBNull.Value)
            });
            e.Id = id;
            SellarAlta(Tabla, id);
            return id;
        });

        public void MarcarRevertido(int endosoId) => EscribirSellado(Tabla, () =>
        {
            Escribir("UPDATE EndosoPoliza SET Revertido = 1, FechaReversion = @F WHERE Id = @Id",
                new[] { Parametro("@F", DateTime.Now), Parametro("@Id", endosoId) });
            SellarFila(Tabla, endosoId);
        });

        internal static EndosoPoliza Mapear(DataRow r)
        {
            return new EndosoPoliza
            {
                Id = Convert.ToInt32(r["Id"]),
                PolizaId = Convert.ToInt32(r["PolizaId"]),
                TipoEndoso = (TipoEndoso)Enum.Parse(typeof(TipoEndoso), r["TipoEndoso"].ToString(), true),
                FechaEndoso = Convert.ToDateTime(r["FechaEndoso"]),
                EmitidoPor = r["EmitidoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["EmitidoPor"]),
                Motivo = r["Motivo"] == DBNull.Value ? null : r["Motivo"].ToString(),
                DatosAnteriores = r["DatosAnteriores"] == DBNull.Value ? null : r["DatosAnteriores"].ToString(),
                DatosNuevos = r["DatosNuevos"] == DBNull.Value ? null : r["DatosNuevos"].ToString(),
                Revertido = Convert.ToBoolean(r["Revertido"]),
                FechaReversion = r["FechaReversion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["FechaReversion"])
            };
        }
    }
}
