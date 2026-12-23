using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace CotizadorSeguros.DAL
{
    public abstract class BaseDAL
    {
        // Cadena de conexion: unica fuente para todo el assembly DAL (la conexion sigue
        // encapsulada en la DAL, no en Web.config). Las credenciales NO van en el codigo:
        // se leen de la variable de entorno INSURMASTER_DB (en produccion la carga el
        // deploy en el app pool de IIS, desde el secret del repo). Sin la variable, se usa
        // la base local de desarrollo.
        public const string VariableConexion = "INSURMASTER_DB";
        private const string CadenaDesarrollo =
            @"Server=(localdb)\MSSQLLocalDB;Database=CotizadorSeguros;Integrated Security=True";

        internal static readonly string CadenaConexion =
            Environment.GetEnvironmentVariable(VariableConexion) ?? CadenaDesarrollo;

        // Tiempo de espera de cada comando, en segundos. 30 es el valor por defecto de
        // SqlCommand. Las pruebas de integracion lo suben (ver BaseDePrueba): con la
        // maquina sin memoria, la lectura de una tabla grande en la verificacion de
        // integridad pasaba los 30 s y la tabla quedaba como NoVerificada.
        internal static int TiempoEsperaSegundos = 30;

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

            var cmd = new SqlCommand(sql, conexion) { CommandType = CommandType.Text, CommandTimeout = TiempoEsperaSegundos };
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
        // para escribir, "Shared" para verificar). Sirve tanto para las tablas selladas
        // como para las de DVH propio (Usuario, Cliente, ...; ver DAL_DigitoVerificador).
        protected T ConLockDeTabla<T>(string tabla, string modo, Func<T> accion)
        {
            DigitoVerificadorFila.ValidarTablaProtegida(tabla);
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

        // ---- Historial de cambios (M-05) ----
        // Modificacion de una fila de las tablas de HistorialDeCambios: la lee antes y despues
        // de escribir y deja una fila en AuditoriaCambio por cada campo que cambio, en la
        // misma transaccion. Un campo que no cambio no deja nada. AuditoriaCambio se
        // bloquea siempre despues que la tabla modificada.
        protected int EscribirFila(string tabla, int id, string sql, IEnumerable<SqlParameter> parametros)
        {
            if (EnTransaccion) return EscribirConHistorial(tabla, id, sql, parametros);
            using (var uow = new UnidadDeTrabajo())
            {
                var filas = EscribirConHistorial(tabla, id, sql, parametros);
                uow.Confirmar();
                return filas;
            }
        }

        private int EscribirConHistorial(string tabla, int id, string sql, IEnumerable<SqlParameter> parametros)
        {
            var antes = Foto(tabla, id);
            var filas = Escribir(sql, parametros);
            if (antes == null) return filas;
            var despues = Foto(tabla, id);
            foreach (var campo in antes.Keys)
                RegistrarCambio(tabla, id, campo, antes[campo], despues[campo]);
            return filas;
        }

        private Dictionary<string, string> Foto(string tabla, int id)
        {
            // Nombres de la lista cerrada de HistorialDeCambios, nunca de la pantalla.
            var columnas = string.Join(", ", HistorialDeCambios.Campos[tabla]
                .Select(c => c.EndsWith("*", StringComparison.Ordinal) ? ColumnaDescifrada(c.TrimEnd('*')) : c));
            var t = Leer("SELECT " + columnas + " FROM " + tabla + " WHERE Id = @IdFoto", new[] { Parametro("@IdFoto", id) });
            return t.Rows.Count == 0 ? null
                : t.Columns.Cast<DataColumn>().ToDictionary(c => c.ColumnName, c => HistorialDeCambios.Texto(t.Rows[0][c]));
        }

        protected void RegistrarCambio(string tabla, int id, string campo, string anterior, string nuevo)
        {
            if (string.Equals(anterior, nuevo, StringComparison.Ordinal)) return;
            const string historial = "AuditoriaCambio";
            EscribirSellado(historial, () => SellarAlta(historial, (int)EscribirEscalar(@"
                INSERT INTO AuditoriaCambio (Tabla, RegistroId, Campo, ValorAnterior, ValorNuevo, UsuarioId, Fecha, IpHash)
                OUTPUT INSERTED.Id
                VALUES (@T, @R, @C, " + Cifrar("@A") + ", " + Cifrar("@N") + ", @U, @F, CASE WHEN @Ip IS NULL THEN NULL ELSE dbo.fn_HashIp(@Ip) END)",
                new[]
                {
                    Parametro("@T", tabla), Parametro("@R", id), Parametro("@C", campo),
                    Parametro("@A", anterior, SqlDbType.NVarChar, -1), Parametro("@N", nuevo, SqlDbType.NVarChar, -1),
                    Parametro("@U", HistorialDeCambios.Usuario(), SqlDbType.Int), Parametro("@F", DateTime.Now),
                    Parametro("@Ip", HistorialDeCambios.Ip(), SqlDbType.NVarChar, 45)
                })));
        }

        // Numero de cotizacion o de poliza: PREFIJO-yyyyMMddHHmmss-nnn, con nnn correlativo
        // dentro del segundo. Se lee y se usa con la tabla bloqueada, en la misma transaccion
        // que el alta: dos altas simultaneas no pueden tomar el mismo. (Antes nnn era al azar
        // y dos altas en el mismo segundo podian chocar con la restriccion UNIQUE.)
        // tabla y columna son constantes del codigo, nunca datos de la pantalla.
        protected string SiguienteNumero(string tabla, string columna, string prefijo)
        {
            if (!EnTransaccion) throw new InvalidOperationException("SiguienteNumero necesita una transaccion abierta.");
            BloquearTabla(tabla, "Exclusive");
            var inicio = prefijo + "-" + DateTime.Now.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-";
            var ultimo = Convert.ToInt32(EscribirEscalar(
                "SELECT ISNULL(MAX(TRY_CONVERT(INT, SUBSTRING(" + columna + ", LEN(@P) + 1, 10))), 0) FROM " + tabla + " WHERE " + columna + " LIKE @P + '%'",
                new[] { Parametro("@P", inicio, SqlDbType.NVarChar, 50) }));
            return inicio + (ultimo + 1).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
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

        // Sella filas RECIEN INSERTADAS. Como la escritura tiene el lock exclusivo de la
        // tabla desde antes del INSERT, son las de Id mayor y el DVV encadenado se
        // actualiza agregandolas (DigitoVerificadorFila.Encadenar), sin leer la tabla.
        // Si no se dan las condiciones (no son las ultimas, o el DVV es del formato
        // anterior) se recalcula completo, pero SOLO si el DVV anterior correspondia a las demas
        // filas. Si falta habiendo filas, o no coincide, alguien toco la base por fuera:
        // recalcular taparia el cambio (ej. borrar parte de la bitacora junto con su
        // DVV). Se lo deja como esta para que el verificador lo informe.
        protected void SellarAlta(string tabla, int id)
        {
            SellarAltas(tabla, new[] { id });
        }

        protected void SellarAltas(string tabla, IEnumerable<int> idsNuevos)
        {
            var ids = new List<int>(idsNuevos);
            if (ids.Count == 0) return;
            ids.Sort();
            // Son enteros: se pueden concatenar sin riesgo de inyeccion.
            var lista = string.Join(",", ids);
            if (!DigitoVerificadorFila.AceptaAltasAlterada(tabla)) ExigirDvvAlDia(tabla, "Id IN (" + lista + ")");
            var dvhs = SellarFilas(tabla, "Id IN (" + lista + ")");

            var dvv = EscribirEscalar("SELECT DVV FROM DigitoVerificador WHERE Tabla = @T",
                new[] { Parametro("@T", tabla) }) as string;
            var sonUltimas = Convert.ToInt32(EscribirEscalar("SELECT COUNT(*) FROM " + tabla + " WHERE Id >= @Id",
                new[] { Parametro("@Id", ids[0]) })) == ids.Count;
            if (sonUltimas && DigitoVerificadorFila.EsEncadenado(dvv) && dvhs.Count == ids.Count)
            {
                foreach (var id in ids) dvv = DigitoVerificadorFila.Encadenar(dvv, dvhs[id]);
                GuardarDVV(tabla, dvv, false);
            }
            else if (DvvCorrespondeSin(tabla, lista, dvv))
                RecalcularDVV(tabla, false);
        }

        // El DVV guardado, es el de la tabla sin contar las filas recien insertadas?
        // Puede estar en el formato anterior (SHA-256, 64 caracteres) si se restauro un
        // backup viejo y todavia no corrio ConvertirDvvEncadenado.
        private bool DvvCorrespondeSin(string tabla, string idsNuevos, string dvv)
        {
            var encadenado = DigitoVerificadorFila.EsEncadenado(dvv);
            if (dvv == null || (!encadenado && dvv.Length != 64)) return false;
            var dt = Leer("SELECT ISNULL(DVH, '') AS DVH FROM " + tabla
                          + " WHERE Id NOT IN (" + idsNuevos + ") ORDER BY Id");
            var dvhs = new List<string>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) dvhs.Add((string)r["DVH"]);
            return dvv == (encadenado ? DigitoVerificadorFila.DvvEncadenado(dvhs)
                                      : DigitoVerificadorFila.DvvConcatenado(dvhs));
        }

        protected void Sellar(string tabla, string filtro, params SqlParameter[] parametros)
        {
            // Los DVH guardados todavia son los de antes de esta escritura (el UPDATE de
            // datos no toca la columna DVH): se controla con ellos.
            ExigirDvvAlDia(tabla, filtro, parametros);
            SellarFilas(tabla, filtro, parametros);
            RecalcularDVV(tabla, false);
        }

        // ---- El DVV guardado corresponde a lo guardado? ----
        // Una modificacion o una baja recalcula el DVV completo con las filas como quedan.
        // Si antes de escribir el DVV ya no correspondia (alguien borro, agrego o cambio
        // filas por fuera), ese recalculo taparia la diferencia. Por eso se controla ANTES
        // de escribir, con el lock exclusivo de la tabla ya tomado, y si no corresponde
        // la escritura se rechaza (IntegridadComprometidaException) y la verificacion la
        // sigue informando. Las altas tambien se rechazan, salvo en las tablas de
        // registro (DigitoVerificadorFila.TablasDeRegistro): ahi se agregan al DVV que
        // habia y, si estaba mal, sigue mal.
        // Sin DVV (lo borraron: lo informa la verificacion y una escritura no lo crea) o
        // con la marca PENDIENTE (espera su baseline) no hay nada que tapar.
        protected void ExigirDvvAlDia(string tabla)
        {
            ExigirDvvAlDia(tabla, null);
        }

        // filtro: las filas que se estan sellando. Una recien insertada (DVH vacio) no
        // estaba en el DVV anterior y no cuenta.
        private void ExigirDvvAlDia(string tabla, string filtro, params SqlParameter[] parametros)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            var dvv = EscribirEscalar("SELECT DVV FROM DigitoVerificador WHERE Tabla = @T",
                new[] { Parametro("@T", tabla) }) as string;
            if (dvv == null || dvv == DigitoVerificadorFila.DvvPendiente) return;

            var nueva = filtro == null ? "0" : "CASE WHEN (" + filtro + ") AND ISNULL(DVH, '') = '' THEN 1 ELSE 0 END";
            // Copias: un SqlParameter no puede estar en dos comandos (SellarFilas usa los originales).
            var copias = new SqlParameter[parametros.Length];
            for (var i = 0; i < parametros.Length; i++) copias[i] = (SqlParameter)((ICloneable)parametros[i]).Clone();
            var dt = Leer("SELECT ISNULL(DVH, '') AS DVH, " + nueva + " AS Nueva FROM " + tabla + " ORDER BY Id", copias);
            var todas = new List<string>(dt.Rows.Count);
            var anteriores = new List<string>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                var dvh = (string)r["DVH"];
                todas.Add(dvh);
                if (Convert.ToInt32(r["Nueva"]) == 0) anteriores.Add(dvh);
            }
            if (DigitoVerificadorFila.DvvCoincide(dvv, todas)) return;
            if (anteriores.Count != todas.Count && DigitoVerificadorFila.DvvCoincide(dvv, anteriores)) return;
            throw new IntegridadComprometidaException(tabla);
        }

        // Re-sella la tabla entera y fuerza el DVV aunque este marcado 'PENDIENTE'.
        // Es el baseline: lo usan la migracion 006 y el RecalcularTodo del webmaster.
        protected void SellarTablaCompleta(string tabla)
        {
            SellarFilas(tabla, "1 = 1");
            RecalcularDVV(tabla, true);
        }

        // Calcula y graba el DVH de las filas del filtro. Devuelve Id -> DVH.
        private Dictionary<int, string> SellarFilas(string tabla, string filtro, params SqlParameter[] parametros)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            var filas = Leer("SELECT * FROM " + tabla + " WHERE " + filtro, parametros);
            var dvhs = new Dictionary<int, string>(filas.Rows.Count);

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
                    var dvh = DigitoVerificadorFila.Calcular(fila);
                    dvhs[Convert.ToInt32(fila["Id"])] = dvh;
                    valores.Add("(@I" + n + ", @D" + n + ")");
                    ps.Add(Parametro("@I" + n, fila["Id"]));
                    ps.Add(Parametro("@D" + n, dvh));
                }
                Escribir("UPDATE t SET DVH = v.DVH FROM " + tabla + " t INNER JOIN (VALUES "
                         + string.Join(", ", valores) + ") AS v(Id, DVH) ON t.Id = v.Id", ps);
            }
            return dvhs;
        }

        // DVV encadenado completo: lee solo la columna DVH (en orden de Id) y encadena en
        // C#. Lo usan las modificaciones, bajas y altas que no son la ultima fila.
        protected void RecalcularDVV(string tabla)
        {
            RecalcularDVV(tabla, false);
        }

        private void RecalcularDVV(string tabla, bool forzar)
        {
            DigitoVerificadorFila.ValidarTabla(tabla);
            var dt = Leer("SELECT ISNULL(DVH, '') AS DVH FROM " + tabla + " ORDER BY Id");
            var dvhs = new List<string>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) dvhs.Add((string)r["DVH"]);
            GuardarDVV(tabla, DigitoVerificadorFila.DvvEncadenado(dvhs), forzar);
        }

        // Mientras la tabla espera su baseline (DVV = 'PENDIENTE', ver migracion 006)
        // una escritura comun no pisa la marca: si lo hiciera, el baseline no se
        // haria y las filas viejas (sin DVH) bloquearian el sistema.
        // Tampoco crea un DVV que falta: todas las tablas lo tienen desde el arranque,
        // aunque esten vacias (DAL_DigitoVerificador.SembrarDvvTablasVacias), asi que si
        // falta lo borraron por fuera, y crearlo taparia el cambio. Solo lo crea el
        // baseline (forzar).
        protected void GuardarDVV(string tabla, string dvv, bool forzar)
        {
            Escribir(@"
                MERGE DigitoVerificador AS d
                USING (SELECT @T AS Tabla, @V AS DVV) AS s
                ON d.Tabla = s.Tabla
                WHEN MATCHED AND (@Forzar = 1 OR d.DVV <> 'PENDIENTE') THEN
                    UPDATE SET DVV = s.DVV, FechaCalculo = GETDATE()
                WHEN NOT MATCHED AND @Forzar = 1 THEN
                    INSERT (Tabla, DVV) VALUES (s.Tabla, s.DVV);",
                new[] { Parametro("@T", tabla), Parametro("@V", dvv), Parametro("@Forzar", forzar) });
        }
    }
}
