-- =============================================================================
-- 004 - Versionado inmutable de polizas (PolizaVersion)
-- =============================================================================
-- Agrega la tabla de revisiones inmutables (append-only) y siembra la rev 0
-- (emision) de las polizas ya existentes. Idempotente: se puede correr varias
-- veces sin duplicar. El DVH queda NULL: el VerificadorIntegridad siembra el
-- baseline solo en el proximo Verificar().
-- =============================================================================

USE CotizadorSeguros;
GO

IF OBJECT_ID('dbo.PolizaVersion', 'U') IS NULL
BEGIN
    CREATE TABLE PolizaVersion (
        Id                   INT             IDENTITY(1,1) NOT NULL,
        PolizaId             INT             NOT NULL,
        NumeroRevision       INT             NOT NULL,
        NumeroEndoso         NVARCHAR(50)    NULL,
        EndosoId             INT             NULL,
        TipoEndoso           NVARCHAR(50)    NOT NULL,
        FechaVigencia        DATE            NOT NULL,
        TipoCoberturaId      INT             NOT NULL,
        Prima                DECIMAL(18,2)   NOT NULL,
        PrimaAjuste          DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PolizaVersion_Ajuste DEFAULT 0,
        Estado               INT             NOT NULL,
        FechaInicio          DATE            NOT NULL,
        FechaFin             DATE            NOT NULL,
        SnapshotVehiculos    NVARCHAR(MAX)   NULL,
        Motivo               NVARCHAR(500)   NULL,
        EmitidoPor           INT             NULL,
        FechaCreacion        DATETIME        NOT NULL CONSTRAINT DF_PolizaVersion_FechaCreacion DEFAULT GETDATE(),
        DVH                  NVARCHAR(64)    NULL,
        CONSTRAINT PK_PolizaVersion PRIMARY KEY (Id),
        CONSTRAINT UQ_PolizaVersion_Rev UNIQUE (PolizaId, NumeroRevision),
        CONSTRAINT FK_PolizaVersion_Poliza        FOREIGN KEY (PolizaId)        REFERENCES Poliza(Id),
        CONSTRAINT FK_PolizaVersion_Endoso        FOREIGN KEY (EndosoId)        REFERENCES EndosoPoliza(Id),
        CONSTRAINT FK_PolizaVersion_TipoCobertura FOREIGN KEY (TipoCoberturaId) REFERENCES TipoCobertura(Id),
        CONSTRAINT FK_PolizaVersion_Usuario       FOREIGN KEY (EmitidoPor)      REFERENCES Usuario(Id)
    );

    CREATE INDEX IX_PolizaVersion_Poliza ON PolizaVersion(PolizaId, NumeroRevision);
END
GO

-- Backfill rev 0 (emision) para polizas que todavia no tienen ninguna version.
INSERT INTO PolizaVersion
    (PolizaId, NumeroRevision, NumeroEndoso, EndosoId, TipoEndoso, FechaVigencia,
     TipoCoberturaId, Prima, PrimaAjuste, Estado, FechaInicio, FechaFin,
     SnapshotVehiculos, Motivo, EmitidoPor, FechaCreacion, DVH)
SELECT
    p.Id,
    0,
    'EMISION',
    (SELECT TOP 1 e.Id FROM EndosoPoliza e
       WHERE e.PolizaId = p.Id AND e.TipoEndoso = 'Activar'
       ORDER BY e.FechaEndoso ASC),
    'Activar',
    p.FechaInicio,
    p.TipoCoberturaId,
    p.Prima,
    0,
    p.Estado,
    p.FechaInicio,
    p.FechaFin,
    (SELECT STRING_AGG(CONCAT(v.Patente, ':', CONVERT(NVARCHAR(20), pv.PrimaVehiculo)), ';')
       FROM PolizaVehiculo pv
       JOIN Vehiculo v ON v.Id = pv.VehiculoId
       WHERE pv.PolizaId = p.Id AND pv.FechaBaja IS NULL),
    'Emision (backfill)',
    p.CreadoPor,
    p.FechaCreacion,
    NULL
FROM Poliza p
WHERE NOT EXISTS (SELECT 1 FROM PolizaVersion pvz WHERE pvz.PolizaId = p.Id);
GO
