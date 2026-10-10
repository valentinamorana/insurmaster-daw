using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    // Persiste el DVV agregado por tabla. El DVH por fila vive en la columna
    // DVH de cada tabla protegida (Usuario, Cliente, ...).
    public class DAL_DigitoVerificador : BaseDAL
    {
        public string ObtenerDVV(string tabla)
        {
            var dt = Leer("SELECT DVV FROM DigitoVerificador WHERE Tabla = @T",
                new[] { Parametro("@T", tabla) });
            return dt.Rows.Count == 0 ? null : dt.Rows[0]["DVV"].ToString();
        }

        public void GuardarDVV(string tabla, string dvv)
        {
            Escribir(@"
                MERGE DigitoVerificador AS d
                USING (SELECT @T AS Tabla, @V AS DVV) AS s ON d.Tabla = s.Tabla
                WHEN MATCHED THEN
                    UPDATE SET DVV = s.DVV, FechaCalculo = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT (Tabla, DVV) VALUES (s.Tabla, s.DVV);",
                new[]
                {
                    Parametro("@T", tabla),
                    Parametro("@V", dvv)
                });
        }

        // ---- Tablas con DVH generico (DigitoVerificadorFila.TablasSelladas) ----

        // Lee la tabla completa en orden de Id y devuelve, por fila, el DVH guardado y
        // el recalculado. No escribe nada: la verificacion es de solo lectura.
        public List<FilaIntegridad> ListarFilas(string tabla)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            var dt = Leer("SELECT * FROM " + tabla + " ORDER BY Id");
            var filas = new List<FilaIntegridad>();
            foreach (DataRow r in dt.Rows)
            {
                filas.Add(new FilaIntegridad
                {
                    Id = Convert.ToInt32(r["Id"]),
                    DvhGuardado = r["DVH"] == DBNull.Value ? null : r["DVH"].ToString(),
                    DvhCalculado = DigitoVerificadorFila.Calcular(r)
                });
            }
            return filas;
        }

        // Filas + DVV leidos juntos y consistentes: la verificacion ve la tabla entre dos
        // escrituras selladas, nunca a mitad de una. Se leen en una transaccion SNAPSHOT
        // (una foto de lo confirmado, sin bloquear a los que escriben: la bitacora puede
        // ser grande y se verifica seguido). Si la base no tiene ALLOW_SNAPSHOT_ISOLATION
        // (o ya hay una transaccion abierta), se usa el lock compartido de la tabla.
        private const int ErrorSnapshotNoHabilitado = 3952;

        public List<FilaIntegridad> ListarFilas(string tabla, out string dvv)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            if (!EnTransaccion)
            {
                try
                {
                    using (var uow = new UnidadDeTrabajo(IsolationLevel.Snapshot))
                    {
                        var resultado = ListarFilas(tabla);
                        dvv = ObtenerDVV(tabla);
                        uow.Confirmar();
                        return resultado;
                    }
                }
                catch (SqlException ex) when (ex.Number == ErrorSnapshotNoHabilitado) { }
            }

            string dvvLeido = null;
            var filas = ConLockDeTabla(tabla, "Shared", () =>
            {
                var resultado = ListarFilas(tabla);
                dvvLeido = ObtenerDVV(tabla);
                return resultado;
            });
            dvv = dvvLeido;
            return filas;
        }

        // Re-sella toda la tabla (baseline). Lo usa RecalcularTodo del webmaster.
        public void SellarTabla(string tabla)
        {
            EscribirSellado(tabla, () => SellarTablaCompleta(tabla));
        }
    }
}
