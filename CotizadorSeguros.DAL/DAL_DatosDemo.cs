#if DEBUG
using System;
using System.Collections.Generic;

namespace CotizadorSeguros.DAL
{
    // SOLO DESARROLLO: no se compila en Release (#if DEBUG).
    //
    // Lo usa DatosDemoHistoricos (BO) para ubicar en su mes una cotizacion recien
    // creada con el flujo normal (Cotizar, Emitir, endosos) y, si se emitio, su
    // poliza, sus versiones y sus endosos. Solo cambia fechas (y las fechas escritas
    // en el texto de un endoso de renovacion): nada de montos, estados ni personas.
    //
    // Mismo sellado que el resto de las escrituras:
    //  - Cotizacion, Poliza y PolizaVersion tienen DVH propio (lo calcula la BO): este
    //    metodo exige una transaccion abierta y la BO lo llama dentro de
    //    VerificadorIntegridad.EscribirProtegido (applock de las tres tablas) y re-sella
    //    esas filas y su DVV en la misma transaccion (SellarCotizacion / SellarPoliza /
    //    SellarPolizaVersion).
    //  - EndosoPoliza tiene DVH generico: se escribe con EscribirSellado (applock de la
    //    tabla, DVH de la fila y DVV) dentro de la misma transaccion.
    public sealed class ReubicacionDemo
    {
        public int CotizacionId { get; set; }
        public DateTime FechaCotizacion { get; set; }
        public DateTime VigenteHasta { get; set; }
        // Solo se aplica si la columna ya tiene valor (la conversion a poliza la completa).
        public DateTime? FechaModificacionCotizacion { get; set; }

        public int? PolizaId { get; set; }
        public DateTime FechaEmision { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        // Estas cuatro solo reemplazan una fecha que la poliza ya tiene: reubicar no
        // inventa una suspension o una cancelacion que no ocurrio.
        public DateTime? FechaActivacion { get; set; }
        public DateTime? FechaSuspension { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public DateTime? FechaModificacionPoliza { get; set; }

        public List<VersionReubicada> Versiones { get; } = new List<VersionReubicada>();
        public List<EndosoReubicado> Endosos { get; } = new List<EndosoReubicado>();
    }

    public sealed class VersionReubicada
    {
        public int Id { get; set; }
        public DateTime FechaVigencia { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public sealed class EndosoReubicado
    {
        public int Id { get; set; }
        public DateTime FechaEndoso { get; set; }
        // null = se deja el texto como esta.
        public string DatosAnteriores { get; set; }
        public string DatosNuevos { get; set; }
    }

    public class DAL_DatosDemo : BaseDAL
    {
        private const string TablaEndoso = "EndosoPoliza";

        // Vencimientos mensuales desde "inicio" y la primera cuota pagada ese dia.
        public void ReubicarCuotas(int polizaId, DateTime inicio) => EscribirSellado("Cuota", () =>
        {
            Escribir(@"UPDATE Cuota SET FechaVencimiento = DATEADD(MONTH, Numero - 1, @I),
                           Estado = CASE WHEN Numero = 1 THEN 'Pagada' ELSE Estado END,
                           FechaPago = CASE WHEN Numero = 1 THEN @I ELSE FechaPago END,
                           MedioPago = CASE WHEN Numero = 1 THEN 'Efectivo' ELSE MedioPago END
                       WHERE PolizaId = @P",
                new[] { Parametro("@I", inicio.Date), Parametro("@P", polizaId) });
            Sellar("Cuota", "PolizaId = @P", Parametro("@P", polizaId));
        });

        public void ReubicarFechas(ReubicacionDemo r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            // Sin la transaccion (y el lock) de la BO, las filas quedarian escritas sin su
            // DVH: el verificador lo veria como una modificacion por fuera de la app.
            if (!EnTransaccion)
                throw new InvalidOperationException("ReubicarFechas requiere la transaccion de VerificadorIntegridad.EscribirProtegido.");

            Exigir1(Escribir(@"
                UPDATE Cotizacion SET
                    Fecha = @F, FechaCreacion = @F, VigenteHasta = @VH,
                    FechaModificacion = CASE WHEN FechaModificacion IS NOT NULL AND @FM IS NOT NULL THEN @FM ELSE FechaModificacion END
                WHERE Id = @Id",
                new[]
                {
                    Parametro("@F", r.FechaCotizacion),
                    Parametro("@VH", r.VigenteHasta.Date),
                    Parametro("@FM", (object)r.FechaModificacionCotizacion ?? DBNull.Value, System.Data.SqlDbType.DateTime),
                    Parametro("@Id", r.CotizacionId)
                }), "Cotizacion", r.CotizacionId);

            if (!r.PolizaId.HasValue) return;
            var polizaId = r.PolizaId.Value;

            Exigir1(Escribir(@"
                UPDATE Poliza SET
                    FechaCreacion = @FC, FechaInicio = @FI, FechaFin = @FF,
                    FechaActivacion   = CASE WHEN FechaActivacion   IS NOT NULL AND @FA  IS NOT NULL THEN @FA  ELSE FechaActivacion   END,
                    FechaSuspension   = CASE WHEN FechaSuspension   IS NOT NULL AND @FS  IS NOT NULL THEN @FS  ELSE FechaSuspension   END,
                    FechaCancelacion  = CASE WHEN FechaCancelacion  IS NOT NULL AND @FCA IS NOT NULL THEN @FCA ELSE FechaCancelacion  END,
                    FechaModificacion = CASE WHEN FechaModificacion IS NOT NULL AND @FM  IS NOT NULL THEN @FM  ELSE FechaModificacion END
                WHERE Id = @Id AND CotizacionId = @Cot",
                new[]
                {
                    Parametro("@FC", r.FechaEmision),
                    Parametro("@FI", r.FechaInicio.Date),
                    Parametro("@FF", r.FechaFin.Date),
                    Parametro("@FA", (object)r.FechaActivacion ?? DBNull.Value, System.Data.SqlDbType.DateTime),
                    Parametro("@FS", (object)r.FechaSuspension ?? DBNull.Value, System.Data.SqlDbType.DateTime),
                    Parametro("@FCA", (object)r.FechaCancelacion ?? DBNull.Value, System.Data.SqlDbType.DateTime),
                    Parametro("@FM", (object)r.FechaModificacionPoliza ?? DBNull.Value, System.Data.SqlDbType.DateTime),
                    Parametro("@Id", polizaId),
                    Parametro("@Cot", r.CotizacionId)
                }), "Poliza", polizaId);

            foreach (var v in r.Versiones)
            {
                Exigir1(Escribir(@"
                    UPDATE PolizaVersion SET
                        FechaVigencia = @FV, FechaInicio = @FI, FechaFin = @FF, FechaCreacion = @FC
                    WHERE Id = @Id AND PolizaId = @P",
                    new[]
                    {
                        Parametro("@FV", v.FechaVigencia.Date),
                        Parametro("@FI", v.FechaInicio.Date),
                        Parametro("@FF", v.FechaFin.Date),
                        Parametro("@FC", v.FechaCreacion),
                        Parametro("@Id", v.Id),
                        Parametro("@P", polizaId)
                    }), "PolizaVersion", v.Id);
            }

            if (r.Endosos.Count == 0) return;
            EscribirSellado(TablaEndoso, () =>
            {
                foreach (var e in r.Endosos)
                {
                    Exigir1(Escribir(@"
                        UPDATE EndosoPoliza SET
                            FechaEndoso = @F,
                            DatosAnteriores = COALESCE(@DA, DatosAnteriores),
                            DatosNuevos = COALESCE(@DN, DatosNuevos)
                        WHERE Id = @Id AND PolizaId = @P",
                        new[]
                        {
                            Parametro("@F", e.FechaEndoso),
                            Parametro("@DA", (object)e.DatosAnteriores ?? DBNull.Value, System.Data.SqlDbType.NVarChar, -1),
                            Parametro("@DN", (object)e.DatosNuevos ?? DBNull.Value, System.Data.SqlDbType.NVarChar, -1),
                            Parametro("@Id", e.Id),
                            Parametro("@P", polizaId)
                        }), TablaEndoso, e.Id);
                    SellarFila(TablaEndoso, e.Id);
                }
            });
        }

        // Cada UPDATE apunta a una fila puntual (y a su padre): si no la encuentra, algo
        // no corresponde y se corta, con rollback de toda la reubicacion.
        private static void Exigir1(int filas, string tabla, int id)
        {
            if (filas != 1)
                throw new InvalidOperationException($"ReubicarFechas: {tabla} #{id} no encontrada ({filas} filas).");
        }
    }
}
#endif
