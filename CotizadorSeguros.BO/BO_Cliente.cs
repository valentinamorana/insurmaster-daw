using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using CotizadorSeguros.BO.Identidad;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Cliente
    {
        private readonly DAL_Cliente _dal = new DAL_Cliente();

        // La cantidad de siniestros se calcula (M-01): la completa la BO en toda lectura.
        public List<Cliente> Listar()
        {
            var lista = _dal.Listar();
            BO_Siniestro.Completar(lista);
            return lista;
        }

        public Cliente ObtenerPorId(int id) => ConSiniestros(_dal.ObtenerPorId(id));

        public Cliente ObtenerPorDni(string dni) => ConSiniestros(_dal.ObtenerPorDni(dni));

        private static Cliente ConSiniestros(Cliente c)
        {
            BO_Siniestro.Completar(c);
            return c;
        }

        public System.Collections.Generic.Dictionary<string, int> ConteoPorZona() => _dal.ConteoPorZona();

        public const string PatenteAbm = CodigoPatente.AbmCliente;

        // Mismo formato que el campo de la pantalla y que el import XML.
        public static bool DniValido(string dni) => dni != null && RxDni.IsMatch(dni);

        // ---- Consulta al padron (RF-05, A-01) ----
        // La usan el boton "Consultar RENAPER" (postback) y Renaper.ashx (AJAX). La
        // pagina ya exige ABM_CLIENTE; la BO lo repite. Cada consulta queda en la
        // bitacora (el DNI va cifrado, como toda descripcion de la bitacora).
        public ResultadoIdentidad ConsultarIdentidad(string dni, out PersonaIdentidad persona)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            dni = (dni ?? "").Trim();
            if (!DniValido(dni)) throw new ExcepcionNegocio(Textos.T("CLIENTES_VAL_DNI_FORMATO"));
            return ConsultarYRegistrar(dni, out persona);
        }

        private static ResultadoIdentidad ConsultarYRegistrar(string dni, out PersonaIdentidad persona)
        {
            var r = ServicioIdentidad.Consultar(dni, out persona);
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Clientes", $"Consulta RENAPER DNI {dni}: {r}",
                r == ResultadoIdentidad.SinServicio ? SeveridadBitacora.Warning : SeveridadBitacora.Info);
            return r;
        }

        // Alta o modificacion desde la pantalla de clientes. Validado lo decide la
        // BO consultando el padron sobre el DNI que realmente se guarda: lo que haya
        // consultado el navegador (AJAX) o un campo oculto del formulario no cuenta.
        // Se consulta en el alta, si cambio el DNI o si el cliente todavia no estaba
        // validado (asi una caida del servicio se reintenta al volver a guardar).
        // identidad: el resultado de la consulta, o null si no hizo falta consultar.
        public int Guardar(Cliente cliente, string versionLeida, out ResultadoIdentidad? identidad)
        {
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));
            BO_Usuario.ExigirPatente(PatenteAbm);
            identidad = null;
            var guardado = cliente.Id > 0 ? _dal.ObtenerPorId(cliente.Id) : null;
            var dni = (cliente.Dni ?? "").Trim();
            var consultar = guardado == null || !guardado.Validado || !string.Equals(guardado.Dni, dni, StringComparison.Ordinal);
            if (consultar)
            {
                identidad = DniValido(dni) ? ConsultarYRegistrar(dni, out _) : ResultadoIdentidad.NoEncontrada;
                cliente.Validado = identidad == ResultadoIdentidad.Verificada;
            }
            else cliente.Validado = true;

            if (cliente.Id == 0) return AltaSinControlDePermiso(cliente);
            Modificar(cliente, versionLeida);
            return cliente.Id;
        }

        // Auditoria A-04: Alta, Modificar, Baja e ImportarXml repiten el control de la pagina.
        public int Alta(Cliente cliente)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            return AltaSinControlDePermiso(cliente);
        }

        // Para Guardar, que ya controlo la patente, y para la semilla y los datos de demo,
        // que dan de alta sin sesion.
        internal int AltaSinControlDePermiso(Cliente cliente)
        {
            ValidarCliente(cliente);
            var anterior = _dal.ObtenerPorDni(cliente.Dni);
            if (anterior != null && anterior.Activo)
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_DNI_DUPLICADO"));
            // El DNI de un cliente dado de baja quedaba "ya registrado" para siempre y
            // no habia forma de volver a habilitarlo: el alta lo reactiva con los datos
            // nuevos (mismo registro, conserva sus vehiculos e historial).
            if (anterior != null)
            {
                ControlarDatosDeRiesgo(anterior, cliente);
                return Reactivar(anterior.Id, cliente);
            }
            Auditoria.AsignarCreacion(cliente);
            // Alta + DVH + DVV en una transaccion con el lock de la tabla: antes eran
            // tres comandos sueltos y un error a mitad dejaba la fila sin DVH.
            var id = VerificadorIntegridad.EscribirProtegido(() =>
            {
                var nuevoId = ControlarDniDuplicado(() => _dal.Alta(cliente));
                VerificadorIntegridad.SellarCliente(nuevoId);
                return nuevoId;
            }, VerificadorIntegridad.TablaCliente);
            cliente.DVH = VerificadorIntegridad.CalcularDVH(cliente);
            BO_Bitacora.LogAlta("Cliente", $"Alta Cliente #{id} {cliente.Dni} {cliente.Apellido}, {cliente.Nombre}");
            return id;
        }

        public void Modificar(Cliente cliente, string versionLeida = null)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            ValidarCliente(cliente);
            // El DNI esta cifrado (no determinista), asi que la base no puede tener un
            // UNIQUE sobre el: la unicidad se controla aca, en el alta y en la modificacion.
            var mismoDni = _dal.ObtenerPorDni(cliente.Dni);
            if (mismoDni != null && mismoDni.Id != cliente.Id)
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_DNI_DUPLICADO"));
            // Una pestana abierta antes de la baja no puede seguir editando: antes
            // decia "Cliente guardado" sobre un registro dado de baja.
            var guardado = _dal.ObtenerPorId(cliente.Id);
            if (guardado == null || !guardado.Activo) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_INACTIVO"));
            Concurrencia.Exigir(guardado, versionLeida);
            ControlarDatosDeRiesgo(guardado, cliente);
            Auditoria.AsignarModificacion(cliente);
            cliente.DVH = VerificadorIntegridad.CalcularDVH(cliente);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                // Se repite con el lock tomado: dos guardados casi simultaneos pasaban
                // los dos el control de arriba y el ultimo pisaba al primero.
                Concurrencia.Exigir(_dal.ObtenerPorId(cliente.Id), versionLeida);
                ControlarDniDuplicado(() => { _dal.Modificar(cliente); return 0; });
                // El DVH se recalcula sobre lo que quedo guardado: el UPDATE no escribe
                // todas las columnas del DVH (ej. Activo).
                VerificadorIntegridad.SellarCliente(cliente.Id);
            }, VerificadorIntegridad.TablaCliente);
            BO_Bitacora.LogModificacion("Cliente", $"Modificación Cliente #{cliente.Id} {cliente.Dni}");
        }

        private int Reactivar(int id, Cliente cliente)
        {
            cliente.Id = id;
            cliente.Activo = true;
            Auditoria.AsignarModificacion(cliente);
            cliente.DVH = VerificadorIntegridad.CalcularDVH(cliente);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Reactivar(id);
                _dal.Modificar(cliente);
                VerificadorIntegridad.SellarCliente(id);
            }, VerificadorIntegridad.TablaCliente);
            BO_Bitacora.LogAlta("Cliente", $"Reactivación Cliente #{id} {cliente.Dni} {cliente.Apellido}, {cliente.Nombre}");
            return id;
        }

        // Aprobacion especial y antecedentes negativos deciden quien puede cotizar y a que
        // precio: destildarlos es como aprobar al cliente, y lo puede hacer solo quien tiene la patente de aprobacion
        // (la misma que exige la cotizacion). Antes un operador editaba el cliente,
        // destildaba "Requiere aprobacion especial" y lo cotizaba igual. Subirlos si
        // lo puede hacer cualquiera.
        private static string ErrorDatosDeRiesgo(Cliente guardado, Cliente nuevo)
        {
            var bajaRiesgo = (guardado.RequiereAprobacionEspecial && !nuevo.RequiereAprobacionEspecial)
                || (guardado.AntecedentesNegativos && !nuevo.AntecedentesNegativos);
            return bajaRiesgo && !BO_Usuario.ActorTienePatente(BO_Cotizacion.PatenteAprobacion)
                ? Textos.T("ERR_CLIENTE_RIESGO_SIN_PERMISO") : null;
        }

        private static void ControlarDatosDeRiesgo(Cliente guardado, Cliente nuevo)
        {
            var error = ErrorDatosDeRiesgo(guardado, nuevo);
            if (error != null) throw new ExcepcionNegocio(error);
        }

        public void Baja(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            var c = _dal.ObtenerPorId(id);
            if (c == null) return;
            // Una poliza en curso no puede quedarse sin titular.
            var poliza = new DAL_Poliza().PolizaEnCursoDeCliente(id);
            if (poliza != null) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_BAJA_CON_POLIZA", poliza));
            c.Activo = false;
            c.DVH = VerificadorIntegridad.CalcularDVH(c);
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Baja(id, Auditoria.UsuarioActual(), c.DVH);
                // c se leyo antes del lock: si otro lo modifico entremedio, el DVH de
                // arriba no corresponde a la fila. Se re-sella sobre lo guardado.
                VerificadorIntegridad.SellarCliente(id);
            }, VerificadorIntegridad.TablaCliente);
            BO_Bitacora.LogBaja("Cliente", $"Baja Cliente #{id}");
        }

        // Si dos altas con el mismo DNI se cruzan, el control previo pasa en las dos y la
        // segunda la rechaza el indice UNIQUE de DniHash: se informa como error de negocio.
        private static T ControlarDniDuplicado<T>(Func<T> escritura)
        {
            try { return escritura(); }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_DNI_DUPLICADO"));
            }
        }

        // ---------- Export / import XML ----------

        private const string FormatoFecha = "yyyy-MM-dd";
        private static readonly XmlSerializer _serializador = new XmlSerializer(typeof(ClientesXml));

        // Exporta los clientes indicados (por defecto, todos los activos) en texto plano
        // (el DAL ya descifra al leer). La GUI pasa los que coinciden con el filtro.
        // Los opcionales vacios se escriben como elemento vacio: XmlSerializer omite
        // los null y el import exige que esten todos los campos.
        // Quita los caracteres que XML 1.0 no admite (datos cargados antes de validar).
        private static string ParaXml(string valor) =>
            valor == null ? "" : new string(valor.Where(XmlConvert.IsXmlChar).ToArray());

        public void ExportarXml(Stream destino, IEnumerable<Cliente> clientes = null)
        {
            var doc = new ClientesXml();
            foreach (var c in clientes ?? Listar())
            {
                doc.Items.Add(new ClienteXml
                {
                    Dni = c.Dni,
                    Nombre = c.Nombre,
                    Apellido = c.Apellido,
                    FechaNacimiento = c.FechaNacimiento.ToString(FormatoFecha, CultureInfo.InvariantCulture),
                    Email = c.Email ?? "",
                    Telefono = c.Telefono ?? "",
                    Direccion = ParaXml(c.Direccion),
                    CodigoPostal = c.CodigoPostal ?? "",
                    AntecedentesNegativos = XmlConvert.ToString(c.AntecedentesNegativos),
                    CantidadSiniestros = c.CantidadSiniestros.ToString(CultureInfo.InvariantCulture),
                    Validado = XmlConvert.ToString(c.Validado),
                    RequiereAprobacionEspecial = XmlConvert.ToString(c.RequiereAprobacionEspecial)
                });
            }
            _serializador.Serialize(destino, doc);
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Cliente", $"Export XML de {doc.Items.Count} clientes");
        }

        // Agrega clientes nuevos y reactiva los dados de baja: un DNI de un cliente
        // inactivo se reactiva con los datos del archivo (mismo registro, conserva sus
        // vehiculos, polizas e historial), igual que el alta manual. Si algun DNI
        // pertenece a un cliente activo o se repite en el archivo, o falta/es invalido
        // algun campo, no se importa nada. Devuelve la cantidad importada.
        // identidadVerificada: consulta de identidad por DNI (la GUI pasa el
        // servicio web). Si se indica, un cliente marcado Validado en el archivo
        // solo queda validado si la consulta lo confirma.
        internal const int MaxClientesXml = 500;

        public int ImportarXml(Stream origen, Func<string, bool> identidadVerificada = null) =>
            ImportarXml(origen, identidadVerificada, out _);

        // avisos: lo que el archivo traia y no se importo. CantidadSiniestros se exporta con
        // el valor calculado, pero no se importa: solo cuentan los siniestros registrados.
        public int ImportarXml(Stream origen, Func<string, bool> identidadVerificada, out List<string> avisos)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            return ImportarXmlSinControlDePermiso(origen, identidadVerificada, out avisos);
        }

        // Las pruebas de los rechazos del archivo, que corren sin base (y sin usuario).
        internal int ImportarXmlSinControlDePermiso(Stream origen, Func<string, bool> identidadVerificada, out List<string> avisos)
        {
            avisos = new List<string>();
            ClientesXml doc;
            // Sin DTD: un archivo con entidades anidadas ("billion laughs") podria
            // consumir toda la memoria del servidor al deserializarlo.
            var opciones = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            try
            {
                using (var lector = XmlReader.Create(origen, opciones))
                    doc = (ClientesXml)_serializador.Deserialize(lector);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is XmlException)
            {
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_XML_INVALIDO"));
            }

            if (doc?.Items == null || doc.Items.Count == 0)
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_XML_VACIO"));
            // Cada cliente validado consulta el padron dentro del mismo request: un
            // archivo con miles demoraba la pagina varios minutos.
            if (doc.Items.Count > MaxClientesXml)
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_XML_MAXIMO", doc.Items.Count, MaxClientesXml));

            var zonas = ZonasValidas();
            var dnisArchivo = new HashSet<string>();
            // Los DNI ya registrados se leen una sola vez (descifrar la tabla por cada
            // cliente del archivo seria un escaneo completo por fila).
            var registrados = _dal.Listar(incluirInactivos: true);
            var dnisActivos = new HashSet<string>(registrados.Where(x => x.Activo).Select(x => x.Dni));
            var inactivosPorDni = new Dictionary<string, int>();
            foreach (var r in registrados.Where(x => !x.Activo)) inactivosPorDni[r.Dni] = r.Id;
            var errores = new List<string>();
            var clientes = new List<Cliente>();

            for (int i = 0; i < doc.Items.Count; i++)
            {
                var erroresFila = new List<string>();
                var c = ConvertirDesdeXml(doc.Items[i], zonas, erroresFila);
                if (c != null)
                {
                    if (!dnisArchivo.Add(c.Dni)) erroresFila.Add(Textos.T("ERR_CLIENTE_XML_DNI_REPETIDO", c.Dni));
                    else if (dnisActivos.Contains(c.Dni)) erroresFila.Add(Textos.T("ERR_CLIENTE_XML_DNI_REGISTRADO", c.Dni));
                    // Reactivar un cliente dado de baja tambien es cambiar sus datos de riesgo.
                    else if (inactivosPorDni.TryGetValue(c.Dni, out var idPrevio))
                    {
                        var errorRiesgo = ErrorDatosDeRiesgo(registrados.First(x => x.Id == idPrevio), c);
                        if (errorRiesgo != null) erroresFila.Add(errorRiesgo);
                    }
                }
                if (erroresFila.Count > 0) errores.Add(Textos.T("ERR_CLIENTE_XML_FILA", i + 1, string.Join("; ", erroresFila)));
                else
                {
                    clientes.Add(c);
                    if (c.CantidadSiniestros > 0) avisos.Add(Textos.T("CLIENTES_MSG_IMPORTAR_SINIESTROS", i + 1, c.CantidadSiniestros));
                    c.CantidadSiniestros = 0;
                }
            }

            if (errores.Count > 0)
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_XML_NINGUNO", string.Join(" | ", errores)));

            // Todo el lote en una sola transaccion: si falla una alta (o el DVV), no
            // queda ningun cliente del archivo a medio importar.
            if (identidadVerificada != null)
                foreach (var c in clientes.Where(x => x.Validado))
                    c.Validado = identidadVerificada(c.Dni);

            var reactivados = new List<int>();
            using (var uow = new UnidadDeTrabajo())
            {
                // Lock de la tabla antes de la primera escritura (ver
                // VerificadorIntegridad.EscribirProtegido).
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaCliente);
                foreach (var c in clientes)
                {
                    if (inactivosPorDni.TryGetValue(c.Dni, out var idInactivo))
                    {
                        c.Id = idInactivo;
                        c.Activo = true;
                        Auditoria.AsignarModificacion(c);
                        c.DVH = VerificadorIntegridad.CalcularDVH(c);
                        _dal.Reactivar(idInactivo);
                        _dal.Modificar(c);
                        reactivados.Add(idInactivo);
                        continue;
                    }
                    Auditoria.AsignarCreacion(c);
                    var id = ControlarDniDuplicado(() => _dal.Alta(c));
                    c.DVH = VerificadorIntegridad.CalcularDVH(c);
                    _dal.ActualizarDVH(id, c.DVH);
                }
                VerificadorIntegridad.RecalcularDVVCliente();
                uow.Confirmar();
            }
            BO_Bitacora.LogAlta("Cliente", $"Import XML de {clientes.Count} clientes"
                + (reactivados.Count > 0 ? $" ({reactivados.Count} reactivados: #{string.Join(", #", reactivados)})" : ""));
            return clientes.Count;
        }

        private static Cliente ConvertirDesdeXml(ClienteXml x, ICollection<string> zonas, List<string> errores)
        {
            string Requerido(string valor, string campo, bool permiteVacio = false)
            {
                if (valor == null) { errores.Add(Textos.T("ERR_CLIENTE_XML_FALTA_CAMPO", campo)); return null; }
                valor = valor.Trim();
                if (valor.Length == 0 && !permiteVacio) { errores.Add(Textos.T("ERR_CLIENTE_XML_CAMPO_VACIO", campo)); return null; }
                return valor;
            }
            bool Booleano(string valor, string campo)
            {
                var v = Requerido(valor, campo);
                if (v == null) return false;
                if (v.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
                if (v.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
                errores.Add(Textos.T("ERR_CLIENTE_XML_BOOLEANO", campo));
                return false;
            }

            var c = new Cliente
            {
                Dni = Requerido(x.Dni, "Dni"),
                Nombre = Requerido(x.Nombre, "Nombre"),
                Apellido = Requerido(x.Apellido, "Apellido"),
                Email = Requerido(x.Email, "Email", permiteVacio: true),
                Telefono = Requerido(x.Telefono, "Telefono", permiteVacio: true),
                Direccion = Requerido(x.Direccion, "Direccion", permiteVacio: true),
                CodigoPostal = Requerido(x.CodigoPostal, "CodigoPostal"),
                AntecedentesNegativos = Booleano(x.AntecedentesNegativos, "AntecedentesNegativos"),
                Validado = Booleano(x.Validado, "Validado"),
                RequiereAprobacionEspecial = Booleano(x.RequiereAprobacionEspecial, "RequiereAprobacionEspecial")
            };

            // Mismas reglas que el alta manual: las dos usan ErroresDeFormato / ErrorDeEdad.
            errores.AddRange(ErroresDeFormato(c, zonas));

            var fecha = Requerido(x.FechaNacimiento, "FechaNacimiento");
            if (fecha != null)
            {
                if (!DateTime.TryParseExact(fecha, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
                    errores.Add(Textos.T("ERR_CLIENTE_XML_FECHA", FormatoFecha));
                else
                {
                    c.FechaNacimiento = f;
                    var errorEdad = ErrorDeEdad(c);
                    if (errorEdad != null) errores.Add(errorEdad);
                }
            }

            // No se importa (se calcula de los siniestros registrados): se lee solo para avisar.
            if (int.TryParse(x.CantidadSiniestros?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var siniestros))
                c.CantidadSiniestros = siniestros;

            if (c.Email == "") c.Email = null;
            if (c.Telefono == "") c.Telefono = null;
            if (c.Direccion == "") c.Direccion = null;
            return errores.Count == 0 ? c : null;
        }

        // ---------- Reglas del cliente ----------
        // Una sola definicion para el alta / modificacion manual y el import XML. Antes
        // el formato de DNI, nombre, email, telefono, la zona y el rango de edad 18-120
        // solo los controlaban los validadores de Clientes.aspx: el alta manual llegaba
        // a la BO sin esos controles y el import tenia su propia copia de las reglas.
        // Los validadores de la pantalla quedan como ayuda visual (avisan antes del
        // postback), pero la regla que vale es esta.

        public const int EdadMinima = 18;
        public const int EdadMaxima = 120;

        private static readonly Regex RxDni = new Regex(@"^[0-9]{8,10}$");
        private static readonly Regex RxNombre = new Regex(@"^(?=.*[a-zA-ZÀ-ÖØ-öø-ÿ])[a-zA-ZÀ-ÖØ-öø-ÿ '’.\-]{1,100}$");
        private static readonly Regex RxEmail = new Regex(@"^(?!.*\.\.)[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$");
        private static readonly Regex RxTelefono = new Regex(@"^(?=(?:[^0-9]*[0-9]){6})[0-9+\- ()]{6,20}$");

        // Edad dentro del rango asegurable. Publica para que el CustomValidator de la
        // pantalla avise con la misma regla (y los mismos limites) que la BO.
        public static bool EdadValida(DateTime fechaNacimiento)
        {
            var edad = new Cliente { FechaNacimiento = fechaNacimiento }.Edad;
            return edad >= EdadMinima && edad <= EdadMaxima;
        }

        // Zonas existentes (claves de los factores de tipo Zona): un cliente con una
        // zona que no existe se cotizaba con el factor por defecto sin aviso.
        private static HashSet<string> ZonasValidas() => new HashSet<string>(
            new BO_FactorRiesgo().ListarPorTipo(TipoFactor.Zona).Select(z => z.Clave),
            StringComparer.OrdinalIgnoreCase);

        // Formato de los datos presentes. Lo que falta lo informa cada caller con su
        // propio mensaje (el import dice que campo del archivo falta).
        private static List<string> ErroresDeFormato(Cliente c, ICollection<string> zonas)
        {
            var errores = new List<string>();
            if (c.Dni != null && !RxDni.IsMatch(c.Dni)) errores.Add(Textos.T("ERR_CLIENTE_XML_DNI"));
            if (c.Nombre != null && !RxNombre.IsMatch(c.Nombre)) errores.Add(Textos.T("ERR_CLIENTE_XML_NOMBRE"));
            if (c.Apellido != null && !RxNombre.IsMatch(c.Apellido)) errores.Add(Textos.T("ERR_CLIENTE_XML_APELLIDO"));
            if (!string.IsNullOrEmpty(c.Email) && (c.Email.Length > 150 || !RxEmail.IsMatch(c.Email))) errores.Add(Textos.T("ERR_CLIENTE_XML_EMAIL"));
            if (!string.IsNullOrEmpty(c.Direccion) && (c.Direccion.Length > 200
                    || ValidacionTexto.TieneCaracteresInvalidos(c.Direccion, false)
                    || !System.Linq.Enumerable.Any(c.Direccion, char.IsLetterOrDigit)))
                errores.Add(Textos.T("ERR_CLIENTE_DIRECCION"));
            if (!string.IsNullOrEmpty(c.Telefono) && !RxTelefono.IsMatch(c.Telefono)) errores.Add(Textos.T("ERR_CLIENTE_XML_TELEFONO"));
            if (!string.IsNullOrEmpty(c.CodigoPostal) && !zonas.Contains(c.CodigoPostal))
                errores.Add(Textos.T("ERR_CLIENTE_XML_ZONA", c.CodigoPostal));
            return errores;
        }

        private static string ErrorDeEdad(Cliente c) =>
            EdadValida(c.FechaNacimiento) ? null : Textos.T("ERR_CLIENTE_XML_EDAD");

        // Validacion del alta y la modificacion manual (y de la reactivacion por alta).
        // Primero los obligatorios, con su mensaje de siempre; despues todas las reglas
        // de formato juntas, para que el usuario vea todos los errores de una vez.
        private static void ValidarCliente(Cliente c)
        {
            if (c == null) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_DNI_REQUERIDO"));
            Normalizar(c);

            if (string.IsNullOrEmpty(c.Dni)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_DNI_REQUERIDO"));
            if (string.IsNullOrEmpty(c.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_NOMBRE_REQUERIDO"));
            if (string.IsNullOrEmpty(c.Apellido)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_APELLIDO_REQUERIDO"));
            if (c.FechaNacimiento == default(DateTime)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_FECHA_NAC_REQUERIDA"));
            // La zona define el factor de riesgo de la prima: sin zona se cotizaba como
            // INTERIOR por defecto. El formulario ya la pedia; ahora tambien la BO.
            if (string.IsNullOrEmpty(c.CodigoPostal)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_ZONA_REQUERIDA"));

            var errores = ErroresDeFormato(c, ZonasValidas());
            var errorEdad = ErrorDeEdad(c);
            if (errorEdad != null) errores.Add(errorEdad);

            if (errores.Count > 0)
            {
                // Los textos compartidos con el import empiezan en minuscula (van despues
                // de "Cliente N:"); como mensaje suelto se muestra con mayuscula inicial.
                var texto = string.Join("; ", errores);
                throw new ExcepcionNegocio(char.ToUpper(texto[0], CultureInfo.CurrentCulture) + texto.Substring(1));
            }
        }

        // Mismo criterio que el import: sin espacios alrededor y los opcionales vacios
        // como null (antes lo hacia el code-behind de Clientes.aspx).
        private static void Normalizar(Cliente c)
        {
            string Limpio(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
            c.Dni = Limpio(c.Dni);
            c.Nombre = Limpio(c.Nombre);
            c.Apellido = Limpio(c.Apellido);
            c.Email = Limpio(c.Email);
            c.Telefono = Limpio(c.Telefono);
            c.Direccion = Limpio(c.Direccion);
            c.CodigoPostal = Limpio(c.CodigoPostal);
        }
    }
}
