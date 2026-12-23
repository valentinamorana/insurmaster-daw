/*
================================================================================
  015 - Cuotas y mora (M-04)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 014 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 015_cuotas.sql
  Parar la app antes de correrlo y levantar despues la version nueva.

  Que hace:
    1. Tabla Cuota (DVH generico), vacia.
    2. Patente REGISTRAR_PAGO (Operador, Supervisor y Administrador).

  NO genera cuotas para las polizas que ya existen: esas siguen como hasta ahora y no
  entran en el control de mora. Tienen cuotas las que se emitan o renueven desde ahora.

  Si Cuota no existe pero ya tiene DVV, alguien la borro por fuera de la app: el script
  se detiene sin cambiar nada y hay que revisarla desde la verificacion de integridad.

  DESPUES DE CORRERLO, HACER UN BACKUP NUEVO: la pantalla de restore rechaza los
  backups anteriores a este script (no tienen las tablas que la app necesita).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('Siniestro', 'U') IS NULL OR OBJECT_ID('Configuracion', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 014 (o uno anterior): correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('Cuota', 'U') IS NULL AND EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Cuota')
BEGIN
    RAISERROR('Cuota no existe pero tiene DVV: se borro por fuera de la app. No se recrea; revisar la verificacion de integridad.', 16, 1);
    SET NOEXEC ON;
END
GO

-- ---------------------------------------------------------------------------
-- 1. Tabla
-- ---------------------------------------------------------------------------
IF OBJECT_ID('Cuota', 'U') IS NULL
BEGIN
    -- Cuotas de las polizas (M-04). DVH generico. Las genera la emision (y la renovacion, por el
    -- periodo que se agrega); la suma da exacta la prima. Una poliza sin cuotas es anterior a
    -- M-04 y no entra en el control de mora.
    CREATE TABLE Cuota (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        PolizaId            INT             NOT NULL,
        Numero              INT             NOT NULL,
        FechaVencimiento    DATE            NOT NULL,
        Importe             DECIMAL(18,2)   NOT NULL,
        Estado              NVARCHAR(20)    NOT NULL,
        FechaPago           DATETIME        NULL,
        MedioPago           NVARCHAR(20)    NULL,
        DVH                 NVARCHAR(64)    NULL,
        CONSTRAINT PK_Cuota PRIMARY KEY (Id),
        CONSTRAINT UQ_Cuota_PolizaNumero UNIQUE (PolizaId, Numero),
        CONSTRAINT FK_Cuota_Poliza FOREIGN KEY (PolizaId) REFERENCES Poliza(Id),
        CONSTRAINT CK_Cuota_Numero CHECK (Numero > 0),
        CONSTRAINT CK_Cuota_Importe CHECK (Importe >= 0),
        CONSTRAINT CK_Cuota_Estado CHECK (Estado IN (N'Pendiente', N'Pagada', N'Vencida')),
        CONSTRAINT CK_Cuota_MedioPago CHECK (MedioPago IN (N'Efectivo', N'Transferencia', N'TarjetaDebito', N'TarjetaCredito')),
        CONSTRAINT CK_Cuota_Pago CHECK ((Estado = N'Pagada' AND FechaPago IS NOT NULL AND MedioPago IS NOT NULL)
            OR (Estado <> N'Pagada' AND FechaPago IS NULL AND MedioPago IS NULL))
    );
    PRINT 'Tabla Cuota creada.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Cuota_EstadoVencimiento')
    CREATE INDEX IX_Cuota_EstadoVencimiento ON Cuota(Estado, FechaVencimiento) INCLUDE (PolizaId);
GO

-- DVV inicial: tabla vacia, "v2:" (como DAL_DigitoVerificador.SembrarDvvTablasVacias).
IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Cuota') AND NOT EXISTS (SELECT 1 FROM Cuota)
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'Cuota', N'v2:');
GO

-- ---------------------------------------------------------------------------
-- 2. Patente nueva (mismo resultado que DatosSemilla.PatentesNuevas)
-- ---------------------------------------------------------------------------
-- Mismo hash que VerificadorIntegridad.Sha256Hex: SHA-256 del texto en UTF-8, hex
-- en minusculas.
CREATE OR ALTER FUNCTION dbo.tmp015_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO
-- bool.ToString() de .NET, como lo serializa VerificadorIntegridad.
CREATE OR ALTER FUNCTION dbo.tmp015_Bit (@b BIT) RETURNS NVARCHAR(5) AS
BEGIN
    RETURN CASE WHEN @b = 1 THEN N'True' ELSE N'False' END;
END
GO
CREATE OR ALTER PROCEDURE dbo.tmp015_AgregarPatente
    @Codigo NVARCHAR(50), @Nombre NVARCHAR(100), @Familia NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM Componente WHERE Codigo = @Codigo) RETURN;

    BEGIN TRANSACTION;
    -- Mismo lock que toma la app al escribir estas tablas (BaseDAL / VerificadorIntegridad).
    DECLARE @r INT;
    EXEC @r = sp_getapplock @Resource = N'DVH:Componente', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de Componente.', 16, 1); RETURN; END
    EXEC @r = sp_getapplock @Resource = N'DVH:FamiliaHijo', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de FamiliaHijo.', 16, 1); RETURN; END

    IF EXISTS (SELECT 1 FROM Componente WHERE Codigo = @Codigo) BEGIN COMMIT; RETURN; END

    DECLARE @DvvComp NVARCHAR(64) = dbo.tmp015_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente));
    DECLARE @DvvFh   NVARCHAR(64) = dbo.tmp015_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo));
    IF NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Componente' AND DVV = @DvvComp)
       OR NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'FamiliaHijo' AND DVV = @DvvFh)
    BEGIN
        ROLLBACK;
        RAISERROR('Los DVV de Componente o FamiliaHijo no coinciden con sus filas: no se agrego %s. Verifica la integridad desde la app.', 16, 1, @Codigo);
        RETURN;
    END

    INSERT INTO Componente (Nombre, TipoComponente, Codigo, EsSistema, FechaCreacion, Activo)
    VALUES (@Nombre, N'Patente', @Codigo, 1, GETDATE(), 1);
    DECLARE @Id INT = SCOPE_IDENTITY();
    -- VerificadorIntegridad.CalcularDVH(Componente): Id|Nombre|TipoComponente|Codigo|EsSistema|Activo|
    UPDATE Componente SET DVH = dbo.tmp015_Sha(CONCAT(Id, N'|', Nombre, N'|', TipoComponente, N'|', Codigo, N'|',
        dbo.tmp015_Bit(EsSistema), N'|', dbo.tmp015_Bit(Activo), N'|'))
    WHERE Id = @Id;

    -- Una o varias familias separadas por coma (VER_REPORTES: Administrador,Supervisor).
    INSERT INTO FamiliaHijo (FamiliaId, HijoId, DVH)
    SELECT f.Id, @Id, dbo.tmp015_Sha(CONCAT(f.Id, N'|', @Id, N'|'))
    FROM Componente f
    WHERE f.TipoComponente = N'Familia' AND f.EsSistema = 1
      AND N',' + REPLACE(@Familia, N' ', N'') + N',' LIKE N'%,' + f.Nombre + N',%';
    DECLARE @Vinculos INT = @@ROWCOUNT;

    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp015_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente))
    WHERE Tabla = N'Componente';
    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp015_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo))
    WHERE Tabla = N'FamiliaHijo';
    COMMIT;
    PRINT CONCAT('Patente ', @Codigo, ' agregada a ', @Vinculos, ' familia(s) de: ', @Familia, '.');
END
GO

EXEC dbo.tmp015_AgregarPatente N'REGISTRAR_PAGO', N'Registro de pagos de cuotas', N'Administrador,Supervisor,Operador';
GO

PRINT '015 aplicado. Levantar la version nueva de la aplicacion y HACER UN BACKUP NUEVO: los anteriores a este script ya no se pueden restaurar desde la app.';
GO
SET NOEXEC OFF;
GO
DROP PROCEDURE IF EXISTS dbo.tmp015_AgregarPatente;
DROP FUNCTION IF EXISTS dbo.tmp015_Bit;
DROP FUNCTION IF EXISTS dbo.tmp015_Sha;
GO
