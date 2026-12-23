/*
================================================================================
  014 - Siniestros (M-01)
================================================================================
  Para una base CotizadorSeguros YA EXISTENTE, con el 013 ya aplicado (una base
  nueva se crea con CotizadorSeguros_DDL.sql / CotizadorSeguros_MASTER.sql /
  InsurMaster_COMPLETO.sql, que ya traen todo esto). Idempotente: se puede correr
  mas de una vez.
    sqlcmd -S <servidor> -I -b -i 014_siniestros.sql
  Parar la app antes de correrlo y levantar despues la version nueva (la anterior
  usa Cliente.CantidadSiniestros, que este script borra).

  Que hace:
    1. Tablas Siniestro y SiniestroHistorial (descripcion y comentarios cifrados,
       DVH generico).
    2. Migra Cliente.CantidadSiniestros: un cliente con N siniestros cargados a mano
       recibe N siniestros historicos aprobados (EsHistorico = 1, sin poliza ni
       vehiculo, "Migrado del valor manual", con la fecha de hoy). Asi su prima no
       cambia. Despues borra la columna y vuelve a sellar Cliente sin ella.
       Desde ahora la cantidad se calcula: aprobados o pagados de los ultimos
       SINIESTROS_ANIOS anios (5 si no se configura otra cosa).
    3. Vista VW_ClienteCompleto con la cantidad calculada.
    4. Patentes DENUNCIAR_SINIESTRO (Operador, Supervisor y Administrador) y
       RESOLVER_SINIESTRO (Supervisor y Administrador).

  El paso 2 vuelve a sellar Cliente: si alguna fila o el DVV de Cliente no coinciden
  con lo guardado (alguien los cambio por fuera de la app), el script se detiene sin
  cambiar nada. Va todo en una transaccion.

  DESPUES DE CORRERLO, HACER UN BACKUP NUEVO: la pantalla de restore rechaza los
  backups anteriores a este script (no tienen las tablas que la app necesita).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
USE CotizadorSeguros;
GO

IF OBJECT_ID('UsuarioDobleFactor', 'U') IS NULL OR OBJECT_ID('Configuracion', 'U') IS NULL
BEGIN
    RAISERROR('Falta el script 013 (o uno anterior): correrlo antes que este.', 16, 1);
    SET NOEXEC ON;
END
GO

-- La columna y las tablas cambian juntas (paso 2, en una transaccion): si la columna ya
-- no esta, las dos tablas tienen que estar, y al reves. Otra combinacion, o una tabla que
-- falta y tiene DVV, es un cambio hecho por fuera de la app: no se toca nada.
IF (COL_LENGTH('Cliente', 'CantidadSiniestros') IS NULL
        AND (OBJECT_ID('Siniestro', 'U') IS NULL OR OBJECT_ID('SiniestroHistorial', 'U') IS NULL))
   OR (COL_LENGTH('Cliente', 'CantidadSiniestros') IS NOT NULL
        AND (OBJECT_ID('Siniestro', 'U') IS NOT NULL OR OBJECT_ID('SiniestroHistorial', 'U') IS NOT NULL
             OR EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla IN (N'Siniestro', N'SiniestroHistorial'))))
BEGIN
    RAISERROR('Cliente, Siniestro o SiniestroHistorial se modificaron por fuera de la app: no se cambia nada. Revisar la verificacion de integridad.', 16, 1);
    SET NOEXEC ON;
END
GO

-- ---------------------------------------------------------------------------
-- Funciones auxiliares (se borran al final)
-- ---------------------------------------------------------------------------
-- Mismo hash que VerificadorIntegridad.Sha256Hex: SHA-256 del texto en UTF-8, hex
-- en minusculas.
CREATE OR ALTER FUNCTION dbo.tmp014_Sha (@t NVARCHAR(MAX)) RETURNS NVARCHAR(64) AS
BEGIN
    RETURN LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256',
        CONVERT(VARCHAR(MAX), ISNULL(@t, N'') COLLATE Latin1_General_100_BIN2_UTF8)), 2));
END
GO
-- bool.ToString() de .NET, como lo serializa VerificadorIntegridad.
CREATE OR ALTER FUNCTION dbo.tmp014_Bit (@b BIT) RETURNS NVARCHAR(5) AS
BEGIN
    RETURN CASE WHEN @b = 1 THEN N'True' ELSE N'False' END;
END
GO
CREATE OR ALTER FUNCTION dbo.tmp014_Desc (@c VARBINARY(MAX)) RETURNS NVARCHAR(MAX) AS
BEGIN
    RETURN CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, @c));
END
GO
-- Las columnas cifradas entran al DVH generico como su texto cifrado en base64.
CREATE OR ALTER FUNCTION dbo.tmp014_Base64 (@b VARBINARY(MAX)) RETURNS NVARCHAR(MAX) AS
BEGIN
    RETURN CAST(N'' AS XML).value('xs:base64Binary(sql:variable("@b"))', 'NVARCHAR(MAX)');
END
GO

-- ---------------------------------------------------------------------------
-- 1 y 2. Tablas, siniestros historicos y Cliente sin CantidadSiniestros
-- ---------------------------------------------------------------------------
-- Lo que nombra a CantidadSiniestros va con EXEC: al volver a correr el script la columna
-- ya no existe y el lote no compilaria.
IF COL_LENGTH('Cliente', 'CantidadSiniestros') IS NOT NULL
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    -- Mismo lock que toma la app al escribir la tabla.
    DECLARE @r INT;
    EXEC @r = sp_getapplock @Resource = N'DVH:Cliente', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @r < 0 BEGIN ROLLBACK; RAISERROR('No se pudo tomar el lock de Cliente.', 16, 1); RETURN; END

    -- Cliente tiene que estar intacta: cada fila con su DVH (formula anterior) y el DVV.
    DECLARE @Mal INT;
    EXEC sp_executesql N'SELECT @Mal = COUNT(*) FROM Cliente WHERE DVH IS NULL OR DVH <> dbo.tmp014_Sha(CONCAT(Id, N''|'', dbo.tmp014_Desc(Dni), N''|'', dbo.tmp014_Desc(Nombre), N''|'', dbo.tmp014_Desc(Apellido), N''|'',
        CONVERT(CHAR(8), FechaNacimiento, 112), N''|'', dbo.tmp014_Bit(AntecedentesNegativos), N''|'', CantidadSiniestros, N''|'', dbo.tmp014_Bit(Activo), N''|'',
        dbo.tmp014_Desc(Email), N''|'', dbo.tmp014_Desc(Telefono), N''|'', dbo.tmp014_Desc(Direccion), N''|'', dbo.tmp014_Desc(CodigoPostal), N''|'',
        dbo.tmp014_Bit(Validado), N''|'', dbo.tmp014_Bit(RequiereAprobacionEspecial), N''|''));',
        N'@Mal INT OUTPUT', @Mal = @Mal OUTPUT;
    IF @Mal > 0 OR NOT EXISTS (SELECT 1 FROM DigitoVerificador WHERE Tabla = N'Cliente' AND DVV =
        dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Cliente)))
    BEGIN
        ROLLBACK;
        RAISERROR('Cliente no coincide con sus digitos verificadores (%d filas distintas): no se cambio nada. Verificar la integridad desde la app antes de migrar.', 16, 1, @Mal);
        RETURN;
    END

    -- Siniestros (M-01). DVH generico. La cantidad de siniestros de un cliente se calcula
    -- de aca (aprobados o pagados de los ultimos SINIESTROS_ANIOS anios). EsHistorico: viene
    -- del valor que antes se cargaba a mano, y es el unico caso sin poliza ni vehiculo.
    CREATE TABLE Siniestro (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        Numero              NVARCHAR(20)    NOT NULL,      -- SIN-yyyyMMdd-nnn
        ClienteId           INT             NOT NULL,
        PolizaId            INT             NULL,
        VehiculoId          INT             NULL,
        FechaOcurrencia     DATE            NOT NULL,
        FechaDenuncia       DATETIME        NOT NULL,
        Tipo                NVARCHAR(20)    NOT NULL,
        Descripcion         VARBINARY(MAX)  NOT NULL,      -- cifrado
        MontoEstimado       DECIMAL(18,2)   NULL,
        MontoAprobado       DECIMAL(18,2)   NULL,
        Estado              NVARCHAR(20)    NOT NULL,
        EsHistorico         BIT             NOT NULL CONSTRAINT DF_Siniestro_EsHistorico DEFAULT 0,
        DVH                 NVARCHAR(64)    NULL,
        CONSTRAINT PK_Siniestro PRIMARY KEY (Id),
        CONSTRAINT UQ_Siniestro_Numero UNIQUE (Numero),
        CONSTRAINT FK_Siniestro_Cliente  FOREIGN KEY (ClienteId)  REFERENCES Cliente(Id),
        CONSTRAINT FK_Siniestro_Poliza   FOREIGN KEY (PolizaId)   REFERENCES Poliza(Id),
        CONSTRAINT FK_Siniestro_Vehiculo FOREIGN KEY (VehiculoId) REFERENCES Vehiculo(Id),
        CONSTRAINT CK_Siniestro_Tipo CHECK (Tipo IN (N'Choque', N'Robo', N'Incendio', N'Granizo', N'Cristales', N'Otro')),
        CONSTRAINT CK_Siniestro_Estado CHECK (Estado IN (N'Denunciado', N'EnEvaluacion', N'Aprobado', N'Rechazado', N'Pagado')),
        CONSTRAINT CK_Siniestro_Montos CHECK ((MontoEstimado IS NULL OR MontoEstimado > 0) AND (MontoAprobado IS NULL OR MontoAprobado > 0)),
        CONSTRAINT CK_Siniestro_Historico CHECK (EsHistorico = 1
            OR (PolizaId IS NOT NULL AND VehiculoId IS NOT NULL AND MontoEstimado IS NOT NULL))
    );

    CREATE INDEX IX_Siniestro_Cliente ON Siniestro(ClienteId, Estado, FechaOcurrencia);
    CREATE INDEX IX_Siniestro_Poliza ON Siniestro(PolizaId);

    -- Historial de cada siniestro: un registro por cambio de estado. DVH generico.
    CREATE TABLE SiniestroHistorial (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        SiniestroId         INT             NOT NULL,
        Fecha               DATETIME        NOT NULL,
        UsuarioId           INT             NULL,          -- NULL: lo hizo el sistema
        EstadoAnterior      NVARCHAR(20)    NULL,
        EstadoNuevo         NVARCHAR(20)    NOT NULL,
        Comentario          VARBINARY(MAX)  NOT NULL,      -- cifrado
        DVH                 NVARCHAR(64)    NULL,
        CONSTRAINT PK_SiniestroHistorial PRIMARY KEY (Id),
        CONSTRAINT FK_SiniestroHistorial_Siniestro FOREIGN KEY (SiniestroId) REFERENCES Siniestro(Id),
        CONSTRAINT FK_SiniestroHistorial_Usuario FOREIGN KEY (UsuarioId) REFERENCES Usuario(Id)
    );

    CREATE INDEX IX_SiniestroHistorial_Siniestro ON SiniestroHistorial(SiniestroId, Id);

    -- Un siniestro historico por cada uno de los N cargados a mano. Sin fracciones de
    -- segundo: DATETIME redondea a 1/300 s y las fechas entran al DVH.
    DECLARE @Ahora DATETIME = CONVERT(DATETIME, CONVERT(CHAR(19), GETDATE(), 126), 126);
    DECLARE @Cantidades TABLE (ClienteId INT PRIMARY KEY, N INT NOT NULL);
    INSERT INTO @Cantidades EXEC (N'SELECT Id, CantidadSiniestros FROM Cliente WHERE CantidadSiniestros > 0');
    OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
    WITH Numeros AS (
        SELECT TOP (ISNULL((SELECT MAX(N) FROM @Cantidades), 0)) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_columns a CROSS JOIN sys.all_columns b)
    INSERT INTO Siniestro (Numero, ClienteId, FechaOcurrencia, FechaDenuncia, Tipo, Descripcion, Estado, EsHistorico)
    SELECT CONCAT(N'SIN-', CONVERT(CHAR(8), @Ahora, 112), N'-', FORMAT(ROW_NUMBER() OVER (ORDER BY c.ClienteId, x.n), '000', 'en-US')),
           c.ClienteId, @Ahora, @Ahora, N'Otro',
           ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), CONVERT(NVARCHAR(MAX), N'Migrado del valor manual')), N'Aprobado', 1
    FROM @Cantidades c JOIN Numeros x ON x.n <= c.N
    ORDER BY c.ClienteId, x.n;
    DECLARE @Historicos INT = @@ROWCOUNT;
    INSERT INTO SiniestroHistorial (SiniestroId, Fecha, EstadoNuevo, Comentario)
    SELECT Id, FechaDenuncia, Estado, ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), CONVERT(NVARCHAR(MAX), N'Migrado del valor manual'))
    FROM Siniestro ORDER BY Id;
    CLOSE SYMMETRIC KEY ClaveInsurMaster;

    -- DVH generico (DigitoVerificadorFila): todas las columnas, en orden, separadas por "|".
    -- Los historicos no tienen poliza, vehiculo ni montos (vacios).
    UPDATE Siniestro SET DVH = dbo.tmp014_Sha(CONCAT(Id, N'|', Numero, N'|', ClienteId, N'|', PolizaId, N'|', VehiculoId, N'|',
        FORMAT(FechaOcurrencia, 'yyyyMMddHHmmssfff', 'en-US'), N'|', FORMAT(FechaDenuncia, 'yyyyMMddHHmmssfff', 'en-US'), N'|', Tipo, N'|',
        dbo.tmp014_Base64(Descripcion), N'|', N'|', N'|', Estado, N'|', CONVERT(CHAR(1), EsHistorico), N'|'));
    UPDATE SiniestroHistorial SET DVH = dbo.tmp014_Sha(CONCAT(Id, N'|', SiniestroId, N'|', FORMAT(Fecha, 'yyyyMMddHHmmssfff', 'en-US'), N'|',
        UsuarioId, N'|', EstadoAnterior, N'|', EstadoNuevo, N'|', dbo.tmp014_Base64(Comentario), N'|'));
    -- DVV encadenado: h = SHA-256(h anterior + DVH), en orden de Id.
    DECLARE @h NVARCHAR(64) = N'', @d NVARCHAR(64);
    DECLARE filas CURSOR LOCAL FAST_FORWARD FOR SELECT DVH FROM Siniestro ORDER BY Id;
    OPEN filas; FETCH NEXT FROM filas INTO @d;
    WHILE @@FETCH_STATUS = 0 BEGIN SET @h = dbo.tmp014_Sha(@h + @d); FETCH NEXT FROM filas INTO @d; END
    CLOSE filas; DEALLOCATE filas;
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'Siniestro', N'v2:' + @h);
    SET @h = N'';
    DECLARE filas CURSOR LOCAL FAST_FORWARD FOR SELECT DVH FROM SiniestroHistorial ORDER BY Id;
    OPEN filas; FETCH NEXT FROM filas INTO @d;
    WHILE @@FETCH_STATUS = 0 BEGIN SET @h = dbo.tmp014_Sha(@h + @d); FETCH NEXT FROM filas INTO @d; END
    CLOSE filas; DEALLOCATE filas;
    INSERT INTO DigitoVerificador (Tabla, DVV) VALUES (N'SiniestroHistorial', N'v2:' + @h);

    -- Cliente sin la columna, vuelto a sellar con la formula nueva
    -- (VerificadorIntegridad.CalcularDVH(Cliente) ya no la incluye). Las restricciones se
    -- buscan por la columna: su nombre puede no ser el de fabrica.
    DECLARE @Quitar NVARCHAR(MAX) = N'';
    SELECT @Quitar = @Quitar + N'ALTER TABLE Cliente DROP CONSTRAINT ' + QUOTENAME(o.name) + N'; '
    FROM (SELECT name FROM sys.default_constraints
          WHERE parent_object_id = OBJECT_ID('Cliente') AND parent_column_id = COLUMNPROPERTY(OBJECT_ID('Cliente'), 'CantidadSiniestros', 'ColumnId')
          UNION ALL
          SELECT name FROM sys.check_constraints
          WHERE parent_object_id = OBJECT_ID('Cliente') AND definition LIKE N'%CantidadSiniestros%') o;
    EXEC (@Quitar);
    EXEC (N'ALTER TABLE Cliente DROP COLUMN CantidadSiniestros;');
    UPDATE Cliente SET DVH = dbo.tmp014_Sha(CONCAT(Id, N'|', dbo.tmp014_Desc(Dni), N'|', dbo.tmp014_Desc(Nombre), N'|', dbo.tmp014_Desc(Apellido), N'|',
        CONVERT(CHAR(8), FechaNacimiento, 112), N'|', dbo.tmp014_Bit(AntecedentesNegativos), N'|', dbo.tmp014_Bit(Activo), N'|',
        dbo.tmp014_Desc(Email), N'|', dbo.tmp014_Desc(Telefono), N'|', dbo.tmp014_Desc(Direccion), N'|', dbo.tmp014_Desc(CodigoPostal), N'|',
        dbo.tmp014_Bit(Validado), N'|', dbo.tmp014_Bit(RequiereAprobacionEspecial), N'|'));
    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Cliente))
    WHERE Tabla = N'Cliente';

    COMMIT;
    DECLARE @Clientes INT = (SELECT COUNT(*) FROM @Cantidades);
    PRINT CONCAT('Siniestros historicos creados: ', @Historicos, ' (de ', @Clientes, ' clientes). Cliente.CantidadSiniestros eliminada.');
END
GO
IF COL_LENGTH('Cliente', 'CantidadSiniestros') IS NOT NULL SET NOEXEC ON;   -- el paso 2 no se hizo
GO

-- ---------------------------------------------------------------------------
-- 3. Vista con la cantidad calculada
-- ---------------------------------------------------------------------------
CREATE OR ALTER VIEW VW_ClienteCompleto AS
SELECT
    c.Id,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Dni))      AS Dni,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Nombre))   AS Nombre,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Apellido)) AS Apellido,
    c.FechaNacimiento,
    DATEDIFF(YEAR, c.FechaNacimiento, GETDATE())
        - CASE WHEN MONTH(c.FechaNacimiento) > MONTH(GETDATE())
                 OR (MONTH(c.FechaNacimiento) = MONTH(GETDATE()) AND DAY(c.FechaNacimiento) > DAY(GETDATE()))
               THEN 1 ELSE 0 END                                          AS Edad,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Email))        AS Email,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Telefono))     AS Telefono,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.Direccion))    AS Direccion,
    CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, c.CodigoPostal)) AS CodigoPostal,
    c.AntecedentesNegativos,
    -- Calculada (M-01), igual que BO_Siniestro: aprobados o pagados de los ultimos
    -- SINIESTROS_ANIOS anios (de 1 a 20; 5 si falta o no es valido).
    (SELECT COUNT(1) FROM Siniestro s
      WHERE s.ClienteId = c.Id AND s.Estado IN (N'Aprobado', N'Pagado')
        AND s.FechaOcurrencia >= DATEADD(YEAR, -ISNULL((SELECT TRY_CONVERT(INT, g.Valor) FROM Configuracion g
                WHERE g.Clave = N'SINIESTROS_ANIOS' AND TRY_CONVERT(INT, g.Valor) BETWEEN 1 AND 20), 5),
              CAST(GETDATE() AS DATE)))                                                    AS CantidadSiniestros,
    c.Validado,
    (SELECT COUNT(1) FROM Vehiculo v WHERE v.ClienteId = c.Id AND v.Activo = 1)            AS CantidadVehiculos,
    (SELECT COUNT(1) FROM Poliza p   WHERE p.ClienteId = c.Id AND p.Activo = 1 AND p.Estado = 1) AS PolizasVigentes,
    c.Activo
FROM Cliente c
WHERE c.Activo = 1;
GO

-- ---------------------------------------------------------------------------
-- 4. Patentes nuevas (mismo resultado que DatosSemilla.PatentesNuevas)
-- ---------------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.tmp014_AgregarPatente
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

    DECLARE @DvvComp NVARCHAR(64) = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente));
    DECLARE @DvvFh   NVARCHAR(64) = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo));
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
    UPDATE Componente SET DVH = dbo.tmp014_Sha(CONCAT(Id, N'|', Nombre, N'|', TipoComponente, N'|', Codigo, N'|',
        dbo.tmp014_Bit(EsSistema), N'|', dbo.tmp014_Bit(Activo), N'|'))
    WHERE Id = @Id;

    -- Una o varias familias separadas por coma (VER_REPORTES: Administrador,Supervisor).
    INSERT INTO FamiliaHijo (FamiliaId, HijoId, DVH)
    SELECT f.Id, @Id, dbo.tmp014_Sha(CONCAT(f.Id, N'|', @Id, N'|'))
    FROM Componente f
    WHERE f.TipoComponente = N'Familia' AND f.EsSistema = 1
      AND N',' + REPLACE(@Familia, N' ', N'') + N',' LIKE N'%,' + f.Nombre + N',%';
    DECLARE @Vinculos INT = @@ROWCOUNT;

    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Componente))
    WHERE Tabla = N'Componente';
    UPDATE DigitoVerificador SET FechaCalculo = GETDATE(),
        DVV = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(ISNULL(DVH, N'') AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY FamiliaId, HijoId) FROM FamiliaHijo))
    WHERE Tabla = N'FamiliaHijo';
    COMMIT;
    PRINT CONCAT('Patente ', @Codigo, ' agregada a ', @Vinculos, ' familia(s) de: ', @Familia, '.');
END
GO

EXEC dbo.tmp014_AgregarPatente N'DENUNCIAR_SINIESTRO', N'Denuncia de siniestros', N'Administrador,Supervisor,Operador';
EXEC dbo.tmp014_AgregarPatente N'RESOLVER_SINIESTRO', N'Resolucion de siniestros', N'Administrador,Supervisor';
GO

PRINT '014 aplicado. Levantar la version nueva de la aplicacion y HACER UN BACKUP NUEVO: los anteriores a este script ya no se pueden restaurar desde la app.';
GO
SET NOEXEC OFF;
GO
DROP PROCEDURE IF EXISTS dbo.tmp014_AgregarPatente;
DROP FUNCTION IF EXISTS dbo.tmp014_Base64;
DROP FUNCTION IF EXISTS dbo.tmp014_Desc;
DROP FUNCTION IF EXISTS dbo.tmp014_Bit;
DROP FUNCTION IF EXISTS dbo.tmp014_Sha;
GO
