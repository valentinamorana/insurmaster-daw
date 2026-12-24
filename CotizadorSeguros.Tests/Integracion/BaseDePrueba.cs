using System;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests.Integracion
{
    // Base LocalDB descartable para los tests de integracion. Se crea una por corrida
    // con el DDL del repo y la semilla de la app, con nombre propio y archivos en la
    // carpeta temporal, y se borra al terminar: la base de desarrollo no se usa.
    //
    // BaseDAL lee la conexion una sola vez por AppDomain. Cada escenario corre en un
    // AppDomain nuevo que apunta a esta base; el dominio de los tests unitarios sigue
    // apuntando al servidor inexistente (ver ConfiguracionTests).
    // Antes de cada escenario la base vuelve a su estado inicial (snapshot).
    [TestClass]
    public static class BaseDePrueba
    {
        private const string Servidor = @"(localdb)\MSSQLLocalDB";
        private static readonly string Nombre = "InsurMasterTests_" + Guid.NewGuid().ToString("N");
        private static readonly string Carpeta = Path.Combine(Path.GetTempPath(), Nombre);
        // Tiempo de espera de SQL en los escenarios, para la app (BaseDAL) y para el SQL
        // directo de las pruebas. Con poca memoria, la verificacion de integridad pasaba
        // los 30 s por defecto al leer Traduccion y la prueba fallaba sin que hubiera
        // ninguna diferencia.
        internal const int TiempoEsperaSegundos = 120;
        private static string Conexion => Armar(Nombre);
        private static bool _intentada;
        private static string _motivoSinBase;

        private static string Armar(string baseDatos) => new SqlConnectionStringBuilder
        {
            DataSource = Servidor, InitialCatalog = baseDatos, IntegratedSecurity = true, ConnectTimeout = 30
        }.ConnectionString;

        // Corre el escenario contra la base recien sembrada. Tiene que ser una lambda sin
        // variables capturadas (se serializa para cruzar al otro AppDomain).
        public static void Ejecutar(Action escenario)
        {
            Asegurar();
            EnMaster($"ALTER DATABASE [{Nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                     $"RESTORE DATABASE [{Nombre}] FROM DATABASE_SNAPSHOT = '{Nombre}_ss'; " +
                     $"ALTER DATABASE [{Nombre}] SET MULTI_USER;");
            Correr(escenario);
        }

        private static void Asegurar()
        {
            if (!_intentada)
            {
                _intentada = true;
                try { EnMaster("SELECT 1"); }
                catch (SqlException ex) { _motivoSinBase = ex.Message; }
                if (_motivoSinBase == null) Crear();
            }
            if (_motivoSinBase != null) Assert.Inconclusive("Sin LocalDB para los tests de integracion: " + _motivoSinBase);
        }

        private static void Crear()
        {
            Directory.CreateDirectory(Carpeta);
            var clave = Guid.NewGuid().ToString("N") + "aA1!";   // master key descartable
            var ddl = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CotizadorSeguros_DDL.sql"));
            ddl = ddl.Replace("CREATE DATABASE CotizadorSeguros;",
                    $"CREATE DATABASE CotizadorSeguros ON (NAME = datos, FILENAME = '{Carpeta}\\datos.mdf') " +
                    $"LOG ON (NAME = registro, FILENAME = '{Carpeta}\\registro.ldf');")
                .Replace("CotizadorSeguros", Nombre)
                .Replace("$(DMK_PASSWORD)", clave);
            using (var cn = new SqlConnection(Armar("master")))
            {
                cn.Open();
                foreach (var lote in Regex.Split(ddl, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                    if (!string.IsNullOrWhiteSpace(lote)) Comando(cn, lote);
            }
            SqlConnection.ClearAllPools();

            Correr(() => DatosSemilla.Inicializar());
            EnMaster($"CREATE DATABASE [{Nombre}_ss] ON (NAME = datos, FILENAME = '{Carpeta}\\datos.ss') AS SNAPSHOT OF [{Nombre}];");
        }

        private static void Correr(Action accion)
        {
            var anterior = Environment.GetEnvironmentVariable(BaseDAL.VariableConexion);
            var dominio = AppDomain.CreateDomain("integracion", null, new AppDomainSetup
            {
                ApplicationBase = AppDomain.CurrentDomain.SetupInformation.ApplicationBase,
                ConfigurationFile = typeof(BaseDePrueba).Assembly.Location + ".config"
            });
            try
            {
                Environment.SetEnvironmentVariable(BaseDAL.VariableConexion, Conexion);
                var ejecutor = (Ejecutor)dominio.CreateInstanceAndUnwrap(typeof(Ejecutor).Assembly.FullName, typeof(Ejecutor).FullName);
                var error = ejecutor.Correr(accion);
                if (error != null) Assert.Fail(error);
            }
            finally
            {
                Environment.SetEnvironmentVariable(BaseDAL.VariableConexion, anterior);
                AppDomain.Unload(dominio);
            }
        }

        private static void EnMaster(string sql)
        {
            using (var cn = new SqlConnection(Armar("master")))
            {
                cn.Open();
                Comando(cn, sql);
            }
        }

        private static void Comando(SqlConnection cn, string sql)
        {
            using (var cmd = new SqlCommand(sql, cn) { CommandTimeout = TiempoEsperaSegundos }) cmd.ExecuteNonQuery();
        }

        [AssemblyCleanup]
        public static void Borrar()
        {
            if (!_intentada || _motivoSinBase != null) return;
            SqlConnection.ClearAllPools();
            EnMaster($"IF DB_ID('{Nombre}_ss') IS NOT NULL DROP DATABASE [{Nombre}_ss]; " +
                     $"IF DB_ID('{Nombre}') IS NOT NULL BEGIN " +
                     $"ALTER DATABASE [{Nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Nombre}]; END; " +
                     // El historial de los backups que hicieron las pruebas (solo los de esta base).
                     $"EXEC msdb.dbo.sp_delete_database_backuphistory @database_name = N'{Nombre}';");
            try { Directory.Delete(Carpeta, true); } catch (IOException) { }
        }

        // ---- Para usar dentro de un escenario ----

        // SQL directo, "por fuera de la aplicacion". Devuelve el primer valor.
        public static object Sql(string sql)
        {
            using (var cn = new SqlConnection(Environment.GetEnvironmentVariable(BaseDAL.VariableConexion)))
            using (var cmd = new SqlCommand(sql, cn) { CommandTimeout = TiempoEsperaSegundos })
            {
                cn.Open();
                return cmd.ExecuteScalar();
            }
        }

        public static int Contar(string desde) => (int)Sql("SELECT COUNT(*) FROM " + desde);

        // Quien opera, segun la BO.
        public static void OperarComo(string usuario) =>
            ContextoUsuario.Configurar(new Operador((int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'"), usuario));

        // Lo mismo, pero el pedido llega desde una IP (para las reglas por IP del login).
        public static void OperarComo(string usuario, string ip) =>
            ContextoUsuario.Configurar(new Operador((int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'"), usuario, ip));

        // Un pedido anonimo (el login) desde una IP.
        public static void DesdeIp(string ip) => ContextoUsuario.Configurar(new Operador(null, null, ip));

        // Un pedido hecho desde el propio servidor (ver IContextoPedido).
        public static void DesdeElServidor() => ContextoUsuario.Configurar(new Operador(null, null, "127.0.0.1", local: true));

        private class Operador : IContextoUsuario, IContextoPedido
        {
            public Operador(int? id, string nombre, string ip = null, bool local = false) { UsuarioId = id; NombreUsuario = nombre; IpCliente = ip; EsPedidoLocal = local; }
            public bool EsPedidoLocal { get; }
            public int? UsuarioId { get; }
            public string NombreUsuario { get; }
            public string IpCliente { get; }
        }

        // Le pone al usuario una contrasena nueva generada para la prueba (asi las
        // pruebas no repiten las de la semilla) y la devuelve. Sella la fila y el DVV
        // como lo haria la aplicacion.
        public static string FijarClave(string usuario)
        {
            var clave = "Pr" + Guid.NewGuid().ToString("N").Substring(0, 10) + "!Z9";
            var u = new DAL_Usuario().ObtenerPorNombre(usuario);
            u.PasswordHash = Hashing.Calcular(clave);
            Sql($"UPDATE Usuario SET PasswordHash = '{u.PasswordHash}', DVH = '{VerificadorIntegridad.CalcularDVH(u)}' WHERE Id = {u.Id}");
            VerificadorIntegridad.RecalcularDVVUsuario();
            return clave;
        }

        // Asigna una patente directa a un usuario, con DVH y DVV.
        public static void AsignarPatente(string usuario, string codigo)
        {
            var usuarioId = (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");
            var patenteId = (int)Sql($"SELECT Id FROM Componente WHERE Codigo = '{codigo}'");
            var dvh = VerificadorIntegridad.CalcularDVH(new UsuarioComponente { UsuarioId = usuarioId, ComponenteId = patenteId });
            Sql($"INSERT INTO UsuarioComponente (UsuarioId, ComponenteId, DVH) VALUES ({usuarioId}, {patenteId}, '{dvh}')");
            VerificadorIntegridad.RecalcularDVVUsuarioComponente();
            VersionSeguridad.Marcar();
        }

        // Configuracion esta sellada (011): un valor de prueba se guarda como lo haria la
        // aplicacion, con DVH y DVV. Acepta valores invalidos (los valida el BO, no la DAL).
        public static void FijarConfiguracion(string clave, string valor) =>
            new DAL_Configuracion().Guardar(clave, valor, null);

        // Borra un parametro y re-sella la tabla, como si nunca se hubiera cargado.
        public static void BorrarConfiguracion(string clave)
        {
            Sql($"DELETE FROM Configuracion WHERE Clave = '{clave}'");
            new DAL_DigitoVerificador().SellarTabla(DAL_Configuracion.Tabla);
        }

        // Deja Configuracion como en una base anterior al script 011: sin Id ni DVH y
        // sin DVV.
        public static void VolverAntesDel011()
        {
            Sql(@"ALTER TABLE Configuracion DROP CONSTRAINT UQ_Configuracion_Id;
                  ALTER TABLE Configuracion DROP COLUMN Id, DVH;
                  DELETE FROM DigitoVerificador WHERE Tabla = 'Configuracion';");
        }

        private class SinCorreo : BO.Correo.IServicioCorreo
        {
            public void Enviar(MensajeCorreo mensaje) { }
        }

        private class Ejecutor : MarshalByRefObject
        {
            // Las excepciones de negocio no son serializables: cruzan como texto.
            public string Correr(Action accion)
            {
                // Las alertas (M-03) salen en el momento y a ningun lado, salvo que la prueba lo cambie.
                BO.AlertaIncidencia.EnSegundoPlano = envio => envio();
                BO.Correo.ServicioCorreo.Reemplazo = new SinCorreo();
                BaseDAL.TiempoEsperaSegundos = TiempoEsperaSegundos;
                try { accion(); return null; }
                catch (Exception ex) { return ex.ToString(); }
                finally { SqlConnection.ClearAllPools(); }
            }
        }
    }
}
