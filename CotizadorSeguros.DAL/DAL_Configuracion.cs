using System;
using System.Data;

namespace CotizadorSeguros.DAL
{
    // Parametros del sistema editables desde la aplicacion (clave -> valor), por
    // ejemplo cada cuanto se hace el backup al iniciar sesion o los umbrales de
    // seguridad del webmaster. Tabla sellada con DVH generico (script 011): la clave
    // primaria es Clave, y Id (identity) es el orden del DVV encadenado.
    //
    // Una base creada antes de existir la tabla, o un backup viejo restaurado, la
    // recibe al arrancar (AsegurarTabla), ya sellada, sin correr un script a mano.
    public class DAL_Configuracion : BaseDAL
    {
        public const string Tabla = "Configuracion";

        public enum ResultadoAsegurar
        {
            SinCambios,
            Creada,       // no existia: se creo vacia, con su DVV inicial
            Sellada,      // existia sin DVH (backup anterior al 011): se sello la tabla
            Inconsistente // le faltan Id/DVH pero tiene DVV: se modifico por fuera, no se toca
        }

        public ResultadoAsegurar AsegurarTabla()
        {
            return EscribirSellado(Tabla, () =>
            {
                var creada = EscribirEscalar(@"
                    IF OBJECT_ID('dbo.Configuracion', 'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.Configuracion (
                            Clave             NVARCHAR(50)  NOT NULL CONSTRAINT PK_Configuracion PRIMARY KEY,
                            Valor             NVARCHAR(200) NOT NULL,
                            FechaModificacion DATETIME2     NULL,
                            ModificadoPor     INT           NULL,
                            Id                INT           IDENTITY(1,1) NOT NULL CONSTRAINT UQ_Configuracion_Id UNIQUE,
                            DVH               NVARCHAR(64)  NULL
                        );
                        SELECT 1;
                    END") != null;
                var tieneDvh = !(EscribirEscalar("SELECT COL_LENGTH('dbo.Configuracion', 'DVH')") is DBNull);
                var tieneDvv = EscribirEscalar("SELECT 1 FROM DigitoVerificador WHERE Tabla = @T",
                    new[] { Parametro("@T", Tabla) }) != null;

                if (!tieneDvh)
                {
                    // Sin DVH pero con DVV: la tabla estuvo sellada y alguien le saco las
                    // columnas. Re-sellarla taparia el cambio: la verificacion lo informa.
                    if (tieneDvv) return ResultadoAsegurar.Inconsistente;
                    Escribir(@"ALTER TABLE dbo.Configuracion ADD
                                   Id  INT          IDENTITY(1,1) NOT NULL CONSTRAINT UQ_Configuracion_Id UNIQUE,
                                   DVH NVARCHAR(64) NULL;");
                    SellarTablaCompleta(Tabla);
                    return ResultadoAsegurar.Sellada;
                }

                // Tabla vacia que nunca tuvo filas y sin DVV (recien creada, o una base
                // nueva del DDL antes del arranque): DVV inicial. Si tuvo filas y falta
                // el DVV, lo borraron por fuera y la verificacion lo informa.
                var sembrado = Escribir(@"
                    INSERT INTO DigitoVerificador (Tabla, DVV) SELECT @T, @V
                    WHERE NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = @T)
                      AND NOT EXISTS (SELECT 1 FROM dbo.Configuracion)
                      AND EXISTS (SELECT 1 FROM sys.identity_columns
                                  WHERE object_id = OBJECT_ID('dbo.Configuracion') AND last_value IS NULL)",
                    new[] { Parametro("@T", Tabla), Parametro("@V", DigitoVerificadorFila.DvvEncadenado(new string[0])) }) > 0;
                return creada || sembrado ? ResultadoAsegurar.Creada : ResultadoAsegurar.SinCambios;
            });
        }

        // null si la clave no esta cargada.
        public string Obtener(string clave)
        {
            var valor = EscribirEscalar("SELECT Valor FROM dbo.Configuracion WHERE Clave = @Clave",
                new[] { Parametro("@Clave", clave) });
            return valor == null || valor == DBNull.Value ? null : (string)valor;
        }

        // Alta o modificacion, sellada en la misma transaccion: el DVH de la fila y el
        // DVV de la tabla quedan al dia con el valor guardado. "enUso": el valor que regia hasta
        // ahora (el guardado o el de fabrica), para el historial de cambios; las marcas internas
        // (versiones de formato, demo) no lo pasan y no van al historial.
        public void Guardar(string clave, string valor, int? usuario, string enUso = null) => EscribirSellado(Tabla, () =>
        {
            var dt = Leer(@"
                MERGE dbo.Configuracion AS t
                USING (SELECT @Clave AS Clave) AS s ON t.Clave = s.Clave
                WHEN MATCHED THEN
                    UPDATE SET Valor = @Valor, FechaModificacion = SYSDATETIME(), ModificadoPor = @Usuario
                WHEN NOT MATCHED THEN
                    INSERT (Clave, Valor, FechaModificacion, ModificadoPor)
                    VALUES (@Clave, @Valor, SYSDATETIME(), @Usuario)
                OUTPUT $action AS Accion, inserted.Id;",
                new[]
                {
                    Parametro("@Clave", clave),
                    Parametro("@Valor", valor),
                    Parametro("@Usuario", (object)usuario ?? DBNull.Value)
                });
            var fila = dt.Rows[0];
            var id = Convert.ToInt32(fila["Id"]);
            if ((string)fila["Accion"] == "INSERT") SellarAlta(Tabla, id);
            else SellarFila(Tabla, id);
            if (enUso != null) RegistrarCambio(Tabla, id, clave, enUso, valor);
        });
    }
}
