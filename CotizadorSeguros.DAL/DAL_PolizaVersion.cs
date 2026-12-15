using System;
using System.Collections.Generic;
using System.Data;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.DAL
{
    public class DAL_PolizaVersion : BaseDAL
    {
        private static readonly string Cols = @"
            Id, PolizaId, NumeroRevision, NumeroEndoso, EndosoId, TipoEndoso,
            FechaVigencia, TipoCoberturaId, Prima, PrimaAjuste, Estado,
            FechaInicio, FechaFin, SnapshotVehiculos, " + ColumnaDescifrada("Motivo") + @", EmitidoPor,
            FechaCreacion, DVH";

        public List<PolizaVersion> ListarPorPoliza(int polizaId)
        {
            // JOIN a TipoCobertura solo para mostrar el nombre en la UI.
            var sql = @"
                SELECT v.Id, v.PolizaId, v.NumeroRevision, v.NumeroEndoso, v.EndosoId, v.TipoEndoso,
                       v.FechaVigencia, v.TipoCoberturaId, v.Prima, v.PrimaAjuste, v.Estado,
                       v.FechaInicio, v.FechaFin, v.SnapshotVehiculos, " + ColumnaDescifrada("v.Motivo") + @", v.EmitidoPor,
                       v.FechaCreacion, v.DVH, tc.Nombre AS NombreCobertura
                FROM PolizaVersion v
                LEFT JOIN TipoCobertura tc ON tc.Id = v.TipoCoberturaId
                WHERE v.PolizaId = @P
                ORDER BY v.NumeroRevision";
            var tabla = Leer(sql, new[] { Parametro("@P", polizaId) });
            var lista = new List<PolizaVersion>();
            foreach (DataRow r in tabla.Rows)
            {
                var v = Mapear(r);
                if (tabla.Columns.Contains("NombreCobertura") && r["NombreCobertura"] != DBNull.Value)
                    v.NombreCobertura = r["NombreCobertura"].ToString();
                lista.Add(v);
            }
            return lista;
        }

        // Proxima revision para una poliza (max + 1; -1 si no hay ninguna => 0).
        public int ProximaRevision(int polizaId)
        {
            var sql = "SELECT ISNULL(MAX(NumeroRevision), -1) + 1 FROM PolizaVersion WHERE PolizaId = @P";
            return Convert.ToInt32(EscribirEscalar(sql, new[] { Parametro("@P", polizaId) }));
        }

        public int Alta(PolizaVersion v)
        {
            var sql = @"
                INSERT INTO PolizaVersion
                    (PolizaId, NumeroRevision, NumeroEndoso, EndosoId, TipoEndoso,
                     FechaVigencia, TipoCoberturaId, Prima, PrimaAjuste, Estado,
                     FechaInicio, FechaFin, SnapshotVehiculos, Motivo, EmitidoPor,
                     FechaCreacion, DVH)
                OUTPUT INSERTED.Id
                VALUES (@P, @Rev, @NE, @EID, @T, @FV, @TC, @Prima, @Aj, @Est,
                        @FI, @FF, @SV, " + Cifrar("@M") + ", @U, @FC, @DVH)";
            var id = (int)EscribirEscalar(sql, new[]
            {
                Parametro("@P", v.PolizaId),
                Parametro("@Rev", v.NumeroRevision),
                Parametro("@NE", (object)v.NumeroEndoso ?? DBNull.Value),
                Parametro("@EID", (object)v.EndosoId ?? DBNull.Value),
                Parametro("@T", v.TipoEndoso.ToString()),
                Parametro("@FV", v.FechaVigencia),
                Parametro("@TC", v.TipoCoberturaId),
                Parametro("@Prima", v.Prima),
                Parametro("@Aj", v.PrimaAjuste),
                Parametro("@Est", (int)v.Estado),
                Parametro("@FI", v.FechaInicio),
                Parametro("@FF", v.FechaFin),
                Parametro("@SV", (object)v.SnapshotVehiculos ?? DBNull.Value),
                Parametro("@M", (object)v.Motivo ?? DBNull.Value),
                Parametro("@U", (object)v.EmitidoPor ?? DBNull.Value),
                Parametro("@FC", v.FechaCreacion),
                Parametro("@DVH", (object)v.DVH ?? DBNull.Value)
            });
            v.Id = id;
            return id;
        }

        public void ActualizarDVH(int id, string dvh)
        {
            Escribir("UPDATE PolizaVersion SET DVH = @DVH WHERE Id = @Id",
                new[] { Parametro("@DVH", dvh), Parametro("@Id", id) });
        }

        // Para el calculo del DVV agregado: todos los DVH ordenados por Id.
        public List<string> ListarDVH()
        {
            var tabla = Leer("SELECT ISNULL(DVH, '') AS DVH FROM PolizaVersion ORDER BY Id");
            var lista = new List<string>();
            foreach (DataRow r in tabla.Rows) lista.Add(r["DVH"].ToString());
            return lista;
        }

        public List<PolizaVersion> Listar()
        {
            var sql = "SELECT " + Cols + " FROM PolizaVersion ORDER BY Id";
            var tabla = Leer(sql);
            var lista = new List<PolizaVersion>();
            foreach (DataRow r in tabla.Rows) lista.Add(Mapear(r));
            return lista;
        }

        // Para re-sellar el DVH sobre la fila tal como quedo guardada.
        public PolizaVersion ObtenerPorId(int id)
        {
            var tabla = Leer("SELECT " + Cols + " FROM PolizaVersion WHERE Id = @Id",
                new[] { Parametro("@Id", id) });
            return tabla.Rows.Count == 0 ? null : Mapear(tabla.Rows[0]);
        }

        internal static PolizaVersion Mapear(DataRow r)
        {
            return new PolizaVersion
            {
                Id = Convert.ToInt32(r["Id"]),
                PolizaId = Convert.ToInt32(r["PolizaId"]),
                NumeroRevision = Convert.ToInt32(r["NumeroRevision"]),
                NumeroEndoso = r["NumeroEndoso"] == DBNull.Value ? null : r["NumeroEndoso"].ToString(),
                EndosoId = r["EndosoId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["EndosoId"]),
                TipoEndoso = (TipoEndoso)Enum.Parse(typeof(TipoEndoso), r["TipoEndoso"].ToString(), true),
                FechaVigencia = Convert.ToDateTime(r["FechaVigencia"]),
                TipoCoberturaId = Convert.ToInt32(r["TipoCoberturaId"]),
                Prima = Convert.ToDecimal(r["Prima"]),
                PrimaAjuste = Convert.ToDecimal(r["PrimaAjuste"]),
                Estado = (EstadoPoliza)Convert.ToInt32(r["Estado"]),
                FechaInicio = Convert.ToDateTime(r["FechaInicio"]),
                FechaFin = Convert.ToDateTime(r["FechaFin"]),
                SnapshotVehiculos = r["SnapshotVehiculos"] == DBNull.Value ? null : r["SnapshotVehiculos"].ToString(),
                Motivo = r["Motivo"] == DBNull.Value ? null : r["Motivo"].ToString(),
                EmitidoPor = r["EmitidoPor"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["EmitidoPor"]),
                FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]),
                DVH = r["DVH"] == DBNull.Value ? null : r["DVH"].ToString()
            };
        }
    }
}
