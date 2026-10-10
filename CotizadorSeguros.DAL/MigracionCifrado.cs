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
                            Dni = " + Cifrar("@Dni") + ", Nombre = " + Cifrar("@Nombre") + ", Apellido = " + Cifrar("@Apellido") + @",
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
        public const string MarcaPendiente = "PENDIENTE";

        public System.Collections.Generic.List<string> SellarTablasPendientes()
        {
            var selladas = new System.Collections.Generic.List<string>();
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
