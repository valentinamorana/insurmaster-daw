using System;

namespace CotizadorSeguros.DAL
{
    // Parametros del sistema editables desde la aplicacion (clave -> valor), por
    // ejemplo cada cuanto se hace el backup al iniciar sesion. Una base creada antes
    // de existir esta tabla la recibe al arrancar la app (AsegurarTabla), sin tener
    // que correr un script a mano.
    public class DAL_Configuracion : BaseDAL
    {
        public void AsegurarTabla()
        {
            Escribir(@"
                IF OBJECT_ID('dbo.Configuracion', 'U') IS NULL
                    CREATE TABLE dbo.Configuracion (
                        Clave             NVARCHAR(50)  NOT NULL CONSTRAINT PK_Configuracion PRIMARY KEY,
                        Valor             NVARCHAR(200) NOT NULL,
                        FechaModificacion DATETIME2     NULL,
                        ModificadoPor     INT           NULL
                    );");
        }

        // null si la clave no esta cargada.
        public string Obtener(string clave)
        {
            var valor = EscribirEscalar("SELECT Valor FROM dbo.Configuracion WHERE Clave = @Clave",
                new[] { Parametro("@Clave", clave) });
            return valor == null || valor == DBNull.Value ? null : (string)valor;
        }

        public void Guardar(string clave, string valor, int? usuario)
        {
            Escribir(@"
                MERGE dbo.Configuracion AS t
                USING (SELECT @Clave AS Clave) AS s ON t.Clave = s.Clave
                WHEN MATCHED THEN
                    UPDATE SET Valor = @Valor, FechaModificacion = SYSDATETIME(), ModificadoPor = @Usuario
                WHEN NOT MATCHED THEN
                    INSERT (Clave, Valor, FechaModificacion, ModificadoPor)
                    VALUES (@Clave, @Valor, SYSDATETIME(), @Usuario);",
                new[]
                {
                    Parametro("@Clave", clave),
                    Parametro("@Valor", valor),
                    Parametro("@Usuario", (object)usuario ?? DBNull.Value)
                });
        }
    }
}
