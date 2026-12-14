using System;
using System.Data;

namespace CotizadorSeguros.DAL
{
    // Migracion unica del cifrado de Cliente: del AES hecho en C# (CifradoAes) al
    // cifrado del motor (ENCRYPTBYKEY). El texto que dejo CifradoAes solo se puede
    // descifrar con la clave de C#, asi que este paso no puede hacerse en SQL puro.
    //
    // Flujo sobre una base existente:
    //   1. database/006_cifrado_sql_y_dvh.sql renombra las columnas viejas de Cliente
    //      a *_Legado y crea las nuevas (VARBINARY) vacias.
    //   2. Al arrancar, la app llama a MigrarClientesLegados(): descifra cada fila con
    //      CifradoAes, la vuelve a guardar con ENCRYPTBYKEY y borra las *_Legado.
    // En una base nueva (DDL consolidado) no hay columnas *_Legado y no hace nada.
    public class DAL_MigracionCifrado : BaseDAL
    {
        private static readonly string[] Columnas =
            { "Dni", "Nombre", "Apellido", "Email", "Telefono", "Direccion", "CodigoPostal" };

        public bool HayClientesLegados()
        {
            var r = EscribirEscalar("SELECT COL_LENGTH('Cliente', 'Dni_Legado')");
            return r != null && r != DBNull.Value;
        }

        // ---- DVV encadenado (ver DigitoVerificadorFila.DvvEncadenado) ----
        // Primer paso del arranque, antes de cualquier escritura: el formato nuevo ("v2:"
        // + 64) no entra en la columna original NVARCHAR(64).
        public void AmpliarColumnaDvv()
        {
            Escribir("IF COL_LENGTH('DigitoVerificador', 'DVV') < 160 "
                     + "ALTER TABLE DigitoVerificador ALTER COLUMN DVV NVARCHAR(80) NOT NULL");
        }

        // Pasa los DVV de las tablas genericas del formato anterior (SHA-256 de los DVH
        // concatenados) al encadenado, SOLO si el DVV actual es valido con la formula
        // anterior: una tabla inconsistente queda como esta, para que la verificacion la
        // siga reportando. Devuelve las tablas convertidas.
        public System.Collections.Generic.List<string> ConvertirDvvEncadenado()
        {
            var convertidas = new System.Collections.Generic.List<string>();
            foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
            {
                EscribirSellado(tabla, () =>
                {
                    var dvv = EscribirEscalar("SELECT DVV FROM DigitoVerificador WHERE Tabla = @T",
                        new[] { Parametro("@T", tabla) }) as string;
                    if (dvv == null || dvv == MarcaPendiente || DigitoVerificadorFila.EsEncadenado(dvv)) return;

                    var dt = Leer("SELECT ISNULL(DVH, '') AS DVH FROM " + tabla + " ORDER BY Id");
                    var dvhs = new System.Collections.Generic.List<string>(dt.Rows.Count);
                    foreach (DataRow r in dt.Rows) dvhs.Add((string)r["DVH"]);
                    if (DigitoVerificadorFila.DvvConcatenado(dvhs) != dvv) return;

                    GuardarDVV(tabla, DigitoVerificadorFila.DvvEncadenado(dvhs), false);
                    convertidas.Add(tabla);
                });
            }
            return convertidas;
        }

        // Paso final de la migracion del DNI: calcula DniHash donde falte, lo pasa a
        // NOT NULL y crea el indice UNIQUE (reemplaza al UQ_Cliente_Dni que el 006 tuvo
        // que borrar). En una base nueva el DDL ya lo trae y no hace nada.
        // Devuelve true si aplico el cambio.
        public bool CompletarDniHash()
        {
            if (EscribirEscalar("SELECT OBJECT_ID('UQ_Cliente_DniHash', 'UQ')") is int) return false;
            if (HayClientesLegados()) return false;   // primero hay que migrar los datos

            IniciarTransaccion();
            try
            {
                Escribir("UPDATE Cliente SET DniHash = dbo.fn_HashDni(" + Descifrar("Dni") + ") WHERE DniHash IS NULL");

                // Hash NULL = el motor no pudo descifrar el DNI o firmar (tipicamente, base
                // restaurada en otra instancia sin re-proteger la Database Master Key).
                if (EscribirEscalar("SELECT COUNT(*) FROM Cliente WHERE DniHash IS NULL") is int sinHash && sinHash > 0)
                    throw new InvalidOperationException(
                        "Migracion del DNI: no se pudo calcular DniHash de " + sinHash + " clientes. "
                        + "Si la base se restauro en otra instancia, abrir la master key y protegerla con la "
                        + "service master key (ver el encabezado de claves en database/CotizadorSeguros_DDL.sql).");

                var repetidos = Leer(@"
                    SELECT STRING_AGG(CAST(Id AS VARCHAR(10)), ',') AS Ids FROM Cliente
                    WHERE DniHash IN (SELECT DniHash FROM Cliente GROUP BY DniHash HAVING COUNT(*) > 1)");
                var ids = repetidos.Rows[0]["Ids"];
                if (ids != DBNull.Value)
                    throw new InvalidOperationException(
                        "Migracion del DNI: hay clientes con el mismo DNI (Id " + ids + "). "
                        + "Corregirlos y reiniciar la app para crear el indice UNIQUE.");

                Escribir(@"
                    ALTER TABLE Cliente ALTER COLUMN DniHash VARBINARY(32) NOT NULL;
                    ALTER TABLE Cliente ADD CONSTRAINT UQ_Cliente_DniHash UNIQUE (DniHash);");
                Confirmar();
                return true;
            }
            catch
            {
                Deshacer();
                throw;
            }
        }

        // Devuelve la cantidad de clientes migrados (0 si no habia nada que migrar).
        public int MigrarClientesLegados()
        {
            if (!HayClientesLegados()) return 0;

            IniciarTransaccion();
            try
            {
                var filas = Leer("SELECT Id, " + string.Join(", ", Array.ConvertAll(Columnas, c => c + "_Legado"))
                                 + " FROM Cliente");
                foreach (DataRow r in filas.Rows)
                {
                    Escribir(@"
                        UPDATE Cliente SET
                            Dni = " + Cifrar("@Dni") + ", DniHash = dbo.fn_HashDni(@Dni), Nombre = " + Cifrar("@Nombre") + ", Apellido = " + Cifrar("@Apellido") + @",
                            Email = " + Cifrar("@Email") + ", Telefono = " + Cifrar("@Telefono") + @",
                            Direccion = " + Cifrar("@Direccion") + ", CodigoPostal = " + Cifrar("@CodigoPostal") + @"
                        WHERE Id = @Id", new[]
                    {
                        Parametro("@Dni", Legado(r, "Dni")),
                        Parametro("@Nombre", Legado(r, "Nombre")),
                        Parametro("@Apellido", Legado(r, "Apellido")),
                        Parametro("@Email", Legado(r, "Email")),
                        Parametro("@Telefono", Legado(r, "Telefono")),
                        Parametro("@Direccion", Legado(r, "Direccion")),
                        Parametro("@CodigoPostal", Legado(r, "CodigoPostal")),
                        Parametro("@Id", r["Id"])
                    });
                }

                // Ya migrado: se sacan las columnas viejas y se restituye el NOT NULL.
                Escribir(@"
                    ALTER TABLE Cliente DROP COLUMN Dni_Legado, Nombre_Legado, Apellido_Legado,
                        Email_Legado, Telefono_Legado, Direccion_Legado, CodigoPostal_Legado;
                    ALTER TABLE Cliente ALTER COLUMN Dni      VARBINARY(MAX) NOT NULL;
                    ALTER TABLE Cliente ALTER COLUMN Nombre   VARBINARY(MAX) NOT NULL;
                    ALTER TABLE Cliente ALTER COLUMN Apellido VARBINARY(MAX) NOT NULL;");

                Confirmar();
                return filas.Rows.Count;
            }
            catch
            {
                Deshacer();
                throw;
            }
        }

        // Baseline de las tablas que pasaron a tener DVH con la migracion 006. El script
        // deja su DVV marcado como 'PENDIENTE' (las filas existentes no tienen DVH y
        // el DVH se calcula en C#, no en SQL). Al arrancar, la app sella esas tablas
        // una unica vez: el DVV deja de ser 'PENDIENTE' y desde ahi rige la verificacion
        // normal. Devuelve las tablas selladas para dejarlo en la bitacora.
        //
        // La marca sola no alcanza: cualquiera con acceso a la base podia modificar una
        // tabla, escribir 'PENDIENTE' en su DVV y esperar un reinicio para que la app
        // aceptara el cambio. Por eso se exige que la migracion 006 este en curso. Si no,
        // la marca queda como una diferencia de integridad y la resuelve el webmaster
        // (recalcular o restaurar).
        public const string MarcaPendiente = "PENDIENTE";

        public System.Collections.Generic.List<string> SellarTablasPendientes()
        {
            var selladas = new System.Collections.Generic.List<string>();
            if (!MigracionEnCurso()) return selladas;
            foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
            {
                var dvv = EscribirEscalar("SELECT DVV FROM DigitoVerificador WHERE Tabla = @T",
                    new[] { Parametro("@T", tabla) });
                if (dvv is string s && s == MarcaPendiente)
                {
                    EscribirSellado(tabla, () => SellarTablaCompleta(tabla));
                    selladas.Add(tabla);
                }
            }
            return selladas;
        }

        // El 006 borra el indice unico del DNI y lo repone CompletarDniHash al final: si
        // el indice esta, la migracion ya termino (o la base nacio con el DDL nuevo).
        private bool MigracionEnCurso()
        {
            return HayClientesLegados()
                || !(EscribirEscalar("SELECT OBJECT_ID('UQ_Cliente_DniHash', 'UQ')") is int);
        }

        private static string Legado(DataRow r, string columna)
        {
            var valor = r[columna + "_Legado"];
            if (valor == DBNull.Value) return null;
            try { return CifradoAes.Descifrar(valor.ToString()); }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException || ex is FormatException)
            {
                // Se aborta toda la migracion (rollback): las columnas *_Legado quedan
                // intactas para corregir ese valor a mano y reintentar.
                throw new InvalidOperationException(
                    $"Migracion de cifrado: no se pudo descifrar Cliente #{r["Id"]}.{columna}_Legado", ex);
            }
        }
    }
}
