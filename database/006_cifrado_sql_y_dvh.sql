/*
================================================================================
  006 - Cifrado con claves de SQL Server + DVH en todas las tablas
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE (una base nueva se crea con
  CotizadorSeguros_DDL.sql, que ya trae todo esto). Idempotente: se puede correr
  mas de una vez.

  La contrasena de la Database Master Key no esta en el script: se pasa al correrlo
  (guardarla en un gestor de contrasenas; hace falta para restaurar en otra instancia).
    sqlcmd -S <servidor> -I -v DMK_PASSWORD="<contrasena>" -i 006_cifrado_sql_y_dvh.sql

  Que hace:
    1. Crea la jerarquia de claves: Database Master Key -> certificado
       CertInsurMaster -> clave simetrica ClaveInsurMaster (AES-256).
    2. Cifra en el motor las columnas sensibles que estaban en texto plano
       (pasan a VARBINARY(MAX) con ENCRYPTBYKEY).
    3. Cliente: sus datos ya estaban cifrados, pero con la clave AES de C#, que
       SQL Server no conoce. Las columnas viejas se renombran a *_Legado y la app,
       al arrancar, las re-cifra con la clave del motor y las borra
       (DAL_MigracionCifrado). Por eso: CORRER ESTE SCRIPT Y DESPUES LEVANTAR LA APP.
       Tambien agrega Cliente.DniHash (dbo.fn_HashDni): la app lo completa y le pone
       el indice UNIQUE, que reemplaza al viejo UQ_Cliente_Dni.
    4. Agrega la columna DVH a las 12 tablas que no la tenian y marca su DVV como
       'PENDIENTE': la app hace el baseline (calcula los DVH) en el primer arranque.
    5. Recrea la vista VW_ClienteCompleto para que descifre.
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

-- ---------------------------------------------------------------------------
-- 1. Claves
-- ---------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = '##MS_DatabaseMasterKey##')
    CREATE MASTER KEY ENCRYPTION BY PASSWORD = '$(DMK_PASSWORD)';
IF NOT EXISTS (SELECT 1 FROM sys.certificates WHERE name = 'CertInsurMaster')
    CREATE CERTIFICATE CertInsurMaster WITH SUBJECT = 'InsurMaster - cifrado de columnas';
IF NOT EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = 'ClaveInsurMaster')
    CREATE SYMMETRIC KEY ClaveInsurMaster WITH ALGORITHM = AES_256
        ENCRYPTION BY CERTIFICATE CertInsurMaster;
GO

-- ---------------------------------------------------------------------------
-- 2. Cifrar columnas en texto plano
-- ---------------------------------------------------------------------------
-- Pasa una columna de texto a VARBINARY(MAX) cifrada, conservando nombre,
-- posicion relativa no (va al final de la tabla) y nulabilidad.
CREATE OR ALTER PROCEDURE dbo.tmp_CifrarColumna
    @Tabla SYSNAME, @Columna SYSNAME, @NoNulo BIT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = @Tabla AND COLUMN_NAME = @Columna AND DATA_TYPE = 'varbinary')
        RETURN;   -- ya migrada

    DECLARE @tmp SYSNAME = @Columna + N'_Cifrado';
    DECLARE @sql NVARCHAR(MAX) =
        N'ALTER TABLE ' + QUOTENAME(@Tabla) + N' ADD ' + QUOTENAME(@tmp) + N' VARBINARY(MAX) NULL;';
    EXEC (@sql);

    SET @sql =
        N'OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
          UPDATE ' + QUOTENAME(@Tabla) + N' SET ' + QUOTENAME(@tmp) +
        N' = ENCRYPTBYKEY(KEY_GUID(''ClaveInsurMaster''), CONVERT(NVARCHAR(MAX), ' + QUOTENAME(@Columna) + N'));
          CLOSE SYMMETRIC KEY ClaveInsurMaster;';
    EXEC (@sql);

    SET @sql = N'ALTER TABLE ' + QUOTENAME(@Tabla) + N' DROP COLUMN ' + QUOTENAME(@Columna) + N';';
    EXEC (@sql);

    DECLARE @viejo NVARCHAR(400) = @Tabla + N'.' + @tmp;
    EXEC sp_rename @viejo, @Columna, 'COLUMN';

    IF @NoNulo = 1
    BEGIN
        SET @sql = N'ALTER TABLE ' + QUOTENAME(@Tabla) + N' ALTER COLUMN ' + QUOTENAME(@Columna) + N' VARBINARY(MAX) NOT NULL;';
        EXEC (@sql);
    END
END
GO

EXEC dbo.tmp_CifrarColumna 'Usuario',        'Email',             0;
EXEC dbo.tmp_CifrarColumna 'Vehiculo',       'NumeroMotor',       0;
EXEC dbo.tmp_CifrarColumna 'Vehiculo',       'NumeroChasis',      0;
EXEC dbo.tmp_CifrarColumna 'Producto',       'Descripcion',       0;
EXEC dbo.tmp_CifrarColumna 'TipoCobertura',  'Descripcion',       0;
EXEC dbo.tmp_CifrarColumna 'FactorRiesgo',   'Descripcion',       0;
EXEC dbo.tmp_CifrarColumna 'Descuento',      'Descripcion',       0;
EXEC dbo.tmp_CifrarColumna 'Poliza',         'MotivoCancelacion', 0;
EXEC dbo.tmp_CifrarColumna 'PolizaVehiculo', 'MotivoBaja',        0;
EXEC dbo.tmp_CifrarColumna 'EndosoPoliza',   'Motivo',            0;
EXEC dbo.tmp_CifrarColumna 'PolizaVersion',  'Motivo',            0;
EXEC dbo.tmp_CifrarColumna 'EventoBitacora', 'Descripcion',       1;
EXEC dbo.tmp_CifrarColumna 'EventoBitacora', 'IpAddress',         0;
GO
DROP PROCEDURE dbo.tmp_CifrarColumna;
GO

-- ---------------------------------------------------------------------------
-- 3. Cliente: columnas con cifrado de C# -> *_Legado (las migra la app)
-- ---------------------------------------------------------------------------
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'Cliente' AND COLUMN_NAME = 'Dni' AND DATA_TYPE <> 'varbinary')
BEGIN
    IF OBJECT_ID('UQ_Cliente_Dni', 'UQ') IS NOT NULL
        ALTER TABLE Cliente DROP CONSTRAINT UQ_Cliente_Dni;

    EXEC sp_rename 'Cliente.Dni',          'Dni_Legado',          'COLUMN';
    EXEC sp_rename 'Cliente.Nombre',       'Nombre_Legado',       'COLUMN';
    EXEC sp_rename 'Cliente.Apellido',     'Apellido_Legado',     'COLUMN';
    EXEC sp_rename 'Cliente.Email',        'Email_Legado',        'COLUMN';
    EXEC sp_rename 'Cliente.Telefono',     'Telefono_Legado',     'COLUMN';
    EXEC sp_rename 'Cliente.Direccion',    'Direccion_Legado',    'COLUMN';
    EXEC sp_rename 'Cliente.CodigoPostal', 'CodigoPostal_Legado', 'COLUMN';

    -- NULL por ahora: la app las completa y despues las pasa a NOT NULL.
    ALTER TABLE Cliente ADD
        Dni          VARBINARY(MAX) NULL,
        Nombre       VARBINARY(MAX) NULL,
        Apellido     VARBINARY(MAX) NULL,
        Email        VARBINARY(MAX) NULL,
        Telefono     VARBINARY(MAX) NULL,
        Direccion    VARBINARY(MAX) NULL,
        CodigoPostal VARBINARY(MAX) NULL;

    -- Las legadas dejan de ser obligatorias (las altas nuevas ya no las llenan).
    ALTER TABLE Cliente ALTER COLUMN Dni_Legado      NVARCHAR(200) NULL;
    ALTER TABLE Cliente ALTER COLUMN Nombre_Legado   NVARCHAR(512) NULL;
    ALTER TABLE Cliente ALTER COLUMN Apellido_Legado NVARCHAR(512) NULL;
END
GO

-- Hash del DNI (busqueda + unicidad sobre el DNI cifrado). Ver el DDL consolidado.
CREATE OR ALTER FUNCTION dbo.fn_HashDni (@Dni NVARCHAR(50)) RETURNS VARBINARY(32) AS
BEGIN
    RETURN HASHBYTES('SHA2_256', SIGNBYCERT(CERT_ID('CertInsurMaster'), @Dni));
END
GO

-- NULL por ahora: la app lo calcula al migrar los clientes y despues lo pasa a
-- NOT NULL con el indice UNIQUE (MigracionCifrado.CompletarDniHash).
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'Cliente' AND COLUMN_NAME = 'DniHash')
    ALTER TABLE Cliente ADD DniHash VARBINARY(32) NULL;
GO

-- ---------------------------------------------------------------------------
-- 4. DVH en las tablas que no lo tenian + DVV pendiente de baseline
-- ---------------------------------------------------------------------------
DECLARE @tablas TABLE (Tabla SYSNAME);
INSERT INTO @tablas VALUES
    ('Producto'), ('TipoCobertura'), ('FactorRiesgo'), ('Descuento'),
    ('CotizacionVehiculo'), ('CotizacionDescuento'), ('FactorRiesgoCliente'),
    ('PolizaVehiculo'), ('EndosoPoliza'), ('EventoBitacora'), ('Idioma'), ('Traduccion');

DECLARE @t SYSNAME, @sql NVARCHAR(MAX);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Tabla FROM @tablas;
OPEN c;
FETCH NEXT FROM c INTO @t;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF COL_LENGTH(@t, 'DVH') IS NULL
    BEGIN
        SET @sql = N'ALTER TABLE ' + QUOTENAME(@t) + N' ADD DVH NVARCHAR(64) NULL;';
        EXEC (@sql);

        MERGE DigitoVerificador AS d
        USING (SELECT @t AS Tabla) AS s ON d.Tabla = s.Tabla
        WHEN MATCHED THEN UPDATE SET DVV = 'PENDIENTE', FechaCalculo = GETDATE()
        WHEN NOT MATCHED THEN INSERT (Tabla, DVV) VALUES (s.Tabla, 'PENDIENTE');
    END
    FETCH NEXT FROM c INTO @t;
END
CLOSE c;
DEALLOCATE c;
GO

-- ---------------------------------------------------------------------------
-- 5. Vista que descifra
-- ---------------------------------------------------------------------------
-- Con el 014 ya aplicado la columna CantidadSiniestros no existe y la vista ya es la nueva.
IF COL_LENGTH('Cliente', 'CantidadSiniestros') IS NOT NULL
EXEC (N'CREATE OR ALTER VIEW VW_ClienteCompleto AS
SELECT
    c.Id,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Dni))      AS Dni,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Nombre))   AS Nombre,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Apellido)) AS Apellido,
    c.FechaNacimiento,
    DATEDIFF(YEAR, c.FechaNacimiento, GETDATE())
        - CASE WHEN MONTH(c.FechaNacimiento) > MONTH(GETDATE())
                 OR (MONTH(c.FechaNacimiento) = MONTH(GETDATE()) AND DAY(c.FechaNacimiento) > DAY(GETDATE()))
               THEN 1 ELSE 0 END                                          AS Edad,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Email))        AS Email,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Telefono))     AS Telefono,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.Direccion))    AS Direccion,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID(''CertInsurMaster''), NULL, c.CodigoPostal)) AS CodigoPostal,
    c.AntecedentesNegativos, c.CantidadSiniestros, c.Validado,
    (SELECT COUNT(1) FROM Vehiculo v WHERE v.ClienteId = c.Id AND v.Activo = 1)            AS CantidadVehiculos,
    (SELECT COUNT(1) FROM Poliza p   WHERE p.ClienteId = c.Id AND p.Activo = 1 AND p.Estado = 1) AS PolizasVigentes,
    c.Activo
FROM Cliente c
WHERE c.Activo = 1;');
GO

-- VW_PolizaActiva es SELECT p.* FROM Poliza: guarda la lista de columnas de cuando se
-- creo. Poliza.MotivoCancelacion se recreo al final de la tabla (paso 2), asi que hay
-- que refrescarla para que no devuelva columnas corridas.
EXEC sp_refreshview 'dbo.VW_PolizaActiva';
GO

PRINT '006 aplicado. Levantar la app: migra los clientes (*_Legado) y hace el baseline de DVH.';
GO
