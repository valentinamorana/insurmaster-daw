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
    }
}
