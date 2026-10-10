using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    public abstract class BaseDAL
    {
        // Cadena de conexion embebida como constante (decision del proyecto):
        // unica fuente de la cadena para todo el assembly DAL.
        internal const string CadenaConexion =
            "Server=servidor.example.com,1433;Database=CotizadorSeguros;User Id=sa;Password=<PASSWORD>;TrustServerCertificate=True;Encrypt=False";

        // Unidad de trabajo ambiental (por hilo): si esta seteada, TODOS los DAL del
        // hilo comparten su conexion + transaccion, haciendo atomica una operacion de
        // negocio multi-tabla (ej. BO_Poliza.Emitir). Ver UnidadDeTrabajo.
        // Nota: asume procesamiento sincronico por request (WebForms). No usar con
        // codigo async que salte de hilo dentro del alcance de la unidad de trabajo.
        [ThreadStatic] private static UnidadDeTrabajo _ambito;
        internal static UnidadDeTrabajo AmbitoActual => _ambito;
        internal static void EstablecerAmbito(UnidadDeTrabajo uow) => _ambito = uow;
        internal static void LimpiarAmbito(UnidadDeTrabajo uow) { if (_ambito == uow) _ambito = null; }

        private SqlConnection _conexionTransaccion;
        private SqlTransaction _transaccion;

        public bool EnTransaccion => _ambito != null || _transaccion != null;

        public void IniciarTransaccion()
        {
            // Si hay una unidad de trabajo ambiental, este DAL participa de ella en
            // vez de abrir una transaccion propia (que quedaria aislada).
            if (_ambito != null) return;

            if (_transaccion != null)
                throw new InvalidOperationException("Ya hay una transaccion activa.");

            _conexionTransaccion = new SqlConnection(CadenaConexion);
            try
            {
                _conexionTransaccion.Open();
                _transaccion = _conexionTransaccion.BeginTransaction();
            }
            catch
            {
                // Evita fuga de conexion del pool si Open()/BeginTransaction() falla.
                _conexionTransaccion.Dispose();
                _conexionTransaccion = null;
                throw;
            }
        }

        public void Confirmar()
        {
            if (_ambito != null) return;        // la unidad de trabajo confirma al final
            if (_transaccion == null) return;
            try { _transaccion.Commit(); }
            finally { LimpiarTransaccion(); }
        }

        public void Deshacer()
        {
            if (_ambito != null) { _ambito.MarcarParaRollback(); return; }
            if (_transaccion == null) return;
            try { _transaccion.Rollback(); }
            finally { LimpiarTransaccion(); }
        }

        private void LimpiarTransaccion()
        {
            _transaccion?.Dispose();
            _conexionTransaccion?.Dispose();
            _transaccion = null;
            _conexionTransaccion = null;
        }

        // Devuelve la conexion + transaccion activa (ambiental o de instancia), si la hay.
        private bool TryConexionActiva(out SqlConnection conexion, out SqlTransaction transaccion)
        {
            if (_ambito != null) { conexion = _ambito.Conexion; transaccion = _ambito.Transaccion; return true; }
            if (_transaccion != null) { conexion = _conexionTransaccion; transaccion = _transaccion; return true; }
            conexion = null; transaccion = null; return false;
        }

        public DataTable Leer(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            var tabla = new DataTable();

            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(tabla);
                }
                return tabla;
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                conexion.Open();
                adapter.Fill(tabla);
            }
            return tabla;
        }

        public int Escribir(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                {
                    return cmd.ExecuteNonQuery();
                }
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            {
                conexion.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public object EscribirEscalar(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                {
                    return cmd.ExecuteScalar();
                }
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            {
                conexion.Open();
                return cmd.ExecuteScalar();
            }
        }

        private static SqlCommand CrearComando(string sql, IEnumerable<SqlParameter> parametros,
                                                SqlConnection conexion, SqlTransaction transaccion)
        {
            // ENCRYPTBYKEY necesita la clave simetrica abierta en la sesion. Se abre en
            // el mismo batch del comando (abrirla dos veces no falla) porque con el pool
            // de conexiones no hay garantia de que siga abierta de un comando a otro.
            if (sql.IndexOf("ENCRYPTBYKEY(", StringComparison.OrdinalIgnoreCase) >= 0)
                sql = AbrirClave + sql;

            var cmd = new SqlCommand(sql, conexion) { CommandType = CommandType.Text };
            if (transaccion != null) cmd.Transaction = transaccion;
            if (parametros != null)
            {
                foreach (var p in parametros)
                    if (p != null) cmd.Parameters.Add(p);
            }
            return cmd;
        }

        protected static SqlParameter Parametro(string nombre, object valor)
        {
            return new SqlParameter(nombre, valor ?? DBNull.Value);
        }

        protected static SqlParameter Parametro(string nombre, object valor, SqlDbType tipo)
        {
            return new SqlParameter(nombre, tipo) { Value = valor ?? DBNull.Value };
        }

        protected static SqlParameter Parametro(string nombre, object valor, SqlDbType tipo, int tamanio)
        {
            return new SqlParameter(nombre, tipo, tamanio) { Value = valor ?? DBNull.Value };
        }

        // ---- Cifrado de columnas con las claves de SQL Server ----
        // Los datos sensibles se cifran DENTRO del motor con una clave simetrica AES-256
        // (ClaveInsurMaster) protegida por un certificado (CertInsurMaster), que a su vez
        // protege la master key de la base. La aplicacion no conoce ninguna clave: solo
        // arma las expresiones SQL. Por eso los datos se pueden descifrar con una
        // consulta SQL (ver database/007_consultas_descifrado.sql).
        internal const string ClaveSimetrica = "ClaveInsurMaster";
        internal const string Certificado = "CertInsurMaster";

        private const string AbrirClave =
            "OPEN SYMMETRIC KEY " + ClaveSimetrica + " DECRYPTION BY CERTIFICATE " + Certificado + ";\n";

        // Expresion que cifra un parametro (o columna) de texto. Se convierte siempre a
        // NVARCHAR(MAX) para que el descifrado devuelva el mismo tipo. NULL queda NULL.
        protected static string Cifrar(string expresion)
        {
            return "ENCRYPTBYKEY(KEY_GUID('" + ClaveSimetrica + "'), CONVERT(NVARCHAR(MAX), " + expresion + "))";
        }

        // Expresion que descifra una columna. DECRYPTBYKEYAUTOCERT abre la clave sola
        // (via el certificado), asi que las lecturas no necesitan OPEN SYMMETRIC KEY.
        protected static string Descifrar(string columna)
        {
            return "CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('" + Certificado + "'), NULL, " + columna + "))";
        }

        // Para listas de SELECT: descifra y conserva el nombre de la columna como alias,
        // asi los Mapear siguen leyendo row["Email"] como texto. "v.NumeroMotor" -> alias NumeroMotor.
        protected static string ColumnaDescifrada(string columna)
        {
            return Descifrar(columna) + " AS " + columna.Substring(columna.LastIndexOf('.') + 1);
        }

        // ---- Integridad generica: DVH por fila y DVV por tabla ----
        // Para las tablas que no tienen un DVH "a medida" en el BO (ver
        // DigitoVerificadorFila). Despues de cada escritura el DAL "sella" las filas
        // tocadas: recalcula su DVH sobre lo que quedo guardado y refresca el DVV.
        //
        // Toda escritura sobre una tabla sellada pasa por EscribirSellado: la escritura,
        // el DVH y el DVV quedan en UNA transaccion, serializada por tabla con un applock
        // tomado ANTES de escribir. Asi:
        //  - el verificador (que lee con el lock compartido) nunca ve una fila a medio
        //    sellar, que antes reportaba como violacion de integridad y bloqueaba logins;
        //  - dos transacciones no pueden tener filas sin confirmar de la misma tabla a la
        //    vez, que es lo que hacia que el escaneo del DVV de una esperara a la otra
        //    (deadlock).
        // Si ya hay una transaccion (propia del DAL o unidad de trabajo) se participa de
        // ella y el lock dura hasta su commit. Si no, se abre una UnidadDeTrabajo (por
        // hilo, no por instancia: hay DAL estaticos compartidos entre requests, como el
        // de la bitacora).
        protected T EscribirSellado<T>(string tabla, Func<T> escritura)
        {
            return ConLockDeTabla(tabla, "Exclusive", escritura);
        }

        protected void EscribirSellado(string tabla, Action escritura)
        {
            EscribirSellado(tabla, () => { escritura(); return 0; });
        }

        // Ejecuta la accion con el applock de la tabla en el modo pedido ("Exclusive"
        // para escribir, "Shared" para verificar).
        protected T ConLockDeTabla<T>(string tabla, string modo, Func<T> accion)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            if (EnTransaccion)
            {
                BloquearTabla(tabla, modo);
                return accion();
            }
            using (var uow = new UnidadDeTrabajo())
            {
                BloquearTabla(tabla, modo);
                var resultado = accion();
                uow.Confirmar();
                return resultado;
            }
        }

        // Applock de SQL Server atado a la transaccion actual (se libera en el commit o
        // rollback). Requiere una transaccion activa.
        protected void BloquearTabla(string tabla, string modo)
        {
            Escribir(@"
                DECLARE @r INT;
                EXEC @r = sp_getapplock @Resource = @Recurso, @LockMode = @Modo,
                                        @LockOwner = 'Transaction', @LockTimeout = 30000;
                IF @r < 0 THROW 50001, 'No se pudo obtener el bloqueo de integridad de la tabla.', 1;",
                new[] { Parametro("@Recurso", "DVH:" + tabla), Parametro("@Modo", modo) });
        }

        protected void SellarFila(string tabla, int id)
        {
            Sellar(tabla, "Id = @IdSellar", Parametro("@IdSellar", id));
        }

        protected void Sellar(string tabla, string filtro, params SqlParameter[] parametros)
        {
            SellarFiltrado(tabla, filtro, false, parametros);
        }

        // Re-sella la tabla entera y fuerza el DVV aunque este marcado 'PENDIENTE'.
        // Es el baseline: lo usan la migracion 006 y el RecalcularTodo del webmaster.
        protected void SellarTablaCompleta(string tabla)
        {
            SellarFiltrado(tabla, "1 = 1", true);
        }

        private void SellarFiltrado(string tabla, string filtro, bool forzarDVV, params SqlParameter[] parametros)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            var filas = Leer("SELECT * FROM " + tabla + " WHERE " + filtro, parametros);

            // Los DVH se graban de a lotes (un UPDATE ... FROM (VALUES ...) por cada 500
            // filas) para que sellar cientos de filas, como el seed de traducciones o
            // el baseline de la bitacora, no sea una ida y vuelta a la base por fila.
            const int lote = 500;
            for (var desde = 0; desde < filas.Rows.Count; desde += lote)
            {
                var hasta = Math.Min(desde + lote, filas.Rows.Count);
                var valores = new List<string>(hasta - desde);
                var ps = new List<SqlParameter>((hasta - desde) * 2);
                for (var i = desde; i < hasta; i++)
                {
                    var fila = filas.Rows[i];
                    var n = i - desde;
                    valores.Add("(@I" + n + ", @D" + n + ")");
                    ps.Add(Parametro("@I" + n, fila["Id"]));
                    ps.Add(Parametro("@D" + n, DigitoVerificadorFila.Calcular(fila)));
                }
                Escribir("UPDATE t SET DVH = v.DVH FROM " + tabla + " t INNER JOIN (VALUES "
                         + string.Join(", ", valores) + ") AS v(Id, DVH) ON t.Id = v.Id", ps);
            }
            RecalcularDVV(tabla, forzarDVV);
        }

        // Sella un conjunto de Ids ya conocidos (ej. los devueltos por OUTPUT INSERTED.Id).
        protected void SellarIds(string tabla, IEnumerable<int> ids)
        {
            var lista = new List<int>(ids);
            if (lista.Count == 0) return;
            // Son enteros: se pueden concatenar sin riesgo de inyeccion.
            Sellar(tabla, "Id IN (" + string.Join(",", lista) + ")");
        }

        // El DVV se calcula en el motor, en una sola sentencia, con la misma formula
        // que VerificadorIntegridad.CalcularDVV: SHA-256 de los DVH concatenados en
        // orden de Id. Al ser una sola sentencia no hay ventana entre leer y guardar.
        protected void RecalcularDVV(string tabla)
        {
            RecalcularDVV(tabla, false);
        }

        // Mientras la tabla espera su baseline (DVV = 'PENDIENTE', ver migracion 006)
        // una escritura comun no pisa la marca: si lo hiciera, el baseline no se
        // haria y las filas viejas (sin DVH) bloquearian el sistema.
        private void RecalcularDVV(string tabla, bool forzar)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            Escribir(@"
                MERGE DigitoVerificador AS d
                USING (SELECT @T AS Tabla,
                              LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', ISNULL(
                                  (SELECT STRING_AGG(CONVERT(VARCHAR(MAX), ISNULL(DVH, '')), '')
                                          WITHIN GROUP (ORDER BY Id)
                                   FROM " + tabla + @"), '')), 2)) AS DVV) AS s
                ON d.Tabla = s.Tabla
                WHEN MATCHED AND (@Forzar = 1 OR d.DVV <> 'PENDIENTE') THEN
                    UPDATE SET DVV = s.DVV, FechaCalculo = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT (Tabla, DVV) VALUES (s.Tabla, s.DVV);",
                new[] { Parametro("@T", tabla), Parametro("@Forzar", forzar) });
        }
    }
}
