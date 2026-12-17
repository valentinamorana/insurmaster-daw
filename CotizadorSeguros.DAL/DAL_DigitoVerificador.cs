using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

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

        // Tablas con DVH propio. baseline: solo RecalcularTodo puede crear un DVV que
        // falta (ver BaseDAL.GuardarDVV).
        public void ActualizarDVV(string tabla, string dvv, bool baseline) => GuardarDVV(tabla, dvv, baseline);

        // ---- DVV de las tablas vacias ----
        // Toda tabla protegida tiene DVV, tambien sin filas: asi un DVV que falta es
        // siempre una diferencia. Antes una tabla vacia sin DVV pasaba por "todavia sin
        // usar" y alcanzaba con borrar las filas y el DVV para que no se notara.
        //
        // Se siembra una sola vez por base (marca en Configuracion) y solo en tablas que
        // nunca tuvieron filas (su identity no se uso): si no, vaciar una tabla y reiniciar
        // la app bastaria para darla por buena. Las que tuvieron filas quedan sin DVV y la
        // verificacion las informa. Limite conocido: Configuracion no tiene DVH.
        // Devuelve las tablas que recibieron su DVV.
        public const string ClaveDvvTablasVacias = "DvvTablasVacias";

        public List<string> SembrarDvvTablasVacias()
        {
            var sembradas = new List<string>();
            var configuracion = new DAL_Configuracion();
            configuracion.AsegurarTabla();
            if (configuracion.Obtener(ClaveDvvTablasVacias) != null) return sembradas;

            foreach (var tabla in DigitoVerificadorFila.TablasDvhPropio)
                SembrarSiNuncaSeUso(tabla, DigitoVerificadorFila.DvvConcatenado(new string[0]), sembradas);
            foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
                SembrarSiNuncaSeUso(tabla, DigitoVerificadorFila.DvvEncadenado(new string[0]), sembradas);

            configuracion.Guardar(ClaveDvvTablasVacias, "1", null);
            return sembradas;
        }

        private void SembrarSiNuncaSeUso(string tabla, string dvvVacio, List<string> sembradas)
        {
            // Los vinculos no tienen identity: no pueden existir sin su tabla principal.
            var conIdentity = tabla == "FamiliaHijo" ? "Componente" : tabla == "UsuarioComponente" ? "Usuario" : tabla;
            var filas = ConLockDeTabla(tabla, "Exclusive", () => Escribir(
                "INSERT INTO DigitoVerificador (Tabla, DVV) SELECT @T, @V "
                + "WHERE NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = @T) "
                + "AND NOT EXISTS (SELECT 1 FROM " + tabla + ") "
                + "AND EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id = OBJECT_ID(@I) AND last_value IS NULL)",
                new[] { Parametro("@T", tabla), Parametro("@V", dvvVacio), Parametro("@I", "dbo." + conIdentity) }));
            if (filas > 0) sembradas.Add(tabla);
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

        // ---- Tablas con DVH propio (DigitoVerificadorFila.TablasDvhPropio) ----
        // El BO calcula su DVH y su DVV (VerificadorIntegridad), pero la escritura de la
        // fila, el DVH y el DVV se serializan por tabla con el mismo applock que
        // EscribirSellado. Antes eran tres comandos sueltos fuera de toda transaccion:
        // un error a mitad, o dos escrituras cruzadas recalculando el DVV, dejaban
        // DVH/DVV inconsistentes y el verificador marcaba "integridad comprometida".

        // Toma el applock exclusivo de la tabla, atado a la transaccion en curso (se
        // libera en su commit o rollback). Hay que llamarlo ANTES de escribir.
        public void BloquearParaEscritura(string tabla)
        {
            if (!DigitoVerificadorFila.TablasDvhPropio.Contains(tabla))
                throw new ArgumentException("Tabla sin DVH propio: " + tabla);
            if (!EnTransaccion)
                throw new InvalidOperationException("El bloqueo de integridad requiere una unidad de trabajo activa.");
            BloquearTabla(tabla, "Exclusive");
        }

        // Lee filas + DVV de una tabla con DVH propio de forma consistente, con el mismo
        // criterio que ListarFilas(tabla, out dvv): SNAPSHOT si la base lo permite, si no
        // el lock compartido de la tabla. Sin esto, una escritura confirmada entre la
        // lectura de las filas y la del DVV daba una diferencia falsa.
        public T LeerConsistente<T>(string tabla, Func<T> lectura)
        {
            if (!DigitoVerificadorFila.TablasDvhPropio.Contains(tabla))
                throw new ArgumentException("Tabla sin DVH propio: " + tabla);
            if (!EnTransaccion)
            {
                try
                {
                    using (var uow = new UnidadDeTrabajo(IsolationLevel.Snapshot))
                    {
                        var resultado = lectura();
                        uow.Confirmar();
                        return resultado;
                    }
                }
                catch (SqlException ex) when (ex.Number == ErrorSnapshotNoHabilitado) { }
            }
            return ConLockDeTabla(tabla, "Shared", lectura);
        }

        // Re-sella toda la tabla (baseline). Lo usa RecalcularTodo del webmaster.
        public void SellarTabla(string tabla)
        {
            EscribirSellado(tabla, () => SellarTablaCompleta(tabla));
        }
    }
}
