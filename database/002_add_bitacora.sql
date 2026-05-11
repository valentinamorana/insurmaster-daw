/*
================================================================================
  Migracion 002 - Agregar tabla EventoBitacora + permiso VER_BITACORA
================================================================================
  Aplicar sobre bases ya existentes (idempotente).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

-- =============================================================================
-- 1. Tabla EventoBitacora
-- =============================================================================

IF OBJECT_ID('dbo.EventoBitacora', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EventoBitacora (
        Id              INT             IDENTITY(1,1) NOT NULL,
        Fecha           DATETIME        NOT NULL CONSTRAINT DF_EventoBitacora_Fecha DEFAULT GETDATE(),
        UsuarioId       INT             NULL,
        NombreUsuario   NVARCHAR(50)    NULL,   -- snapshot por si se borra el usuario
        TipoEvento      NVARCHAR(40)    NOT NULL,
        Modulo          NVARCHAR(40)    NOT NULL,
        Descripcion     NVARCHAR(1000)  NOT NULL,
        Severidad       NVARCHAR(20)    NOT NULL CONSTRAINT DF_EventoBitacora_Severidad DEFAULT 'Info',
        IpAddress       NVARCHAR(45)    NULL,
        CONSTRAINT PK_EventoBitacora PRIMARY KEY (Id),
        CONSTRAINT FK_EventoBitacora_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario(Id),
        CONSTRAINT CK_EventoBitacora_Severidad
            CHECK (Severidad IN ('Info', 'Warning', 'Error', 'Critical'))
    );

    -- Indices para consultas tipicas de la pantalla Bitacora.aspx
    CREATE INDEX IX_EventoBitacora_Fecha    ON dbo.EventoBitacora(Fecha DESC);
    CREATE INDEX IX_EventoBitacora_Usuario  ON dbo.EventoBitacora(UsuarioId, Fecha DESC);
    CREATE INDEX IX_EventoBitacora_Modulo   ON dbo.EventoBitacora(Modulo, Fecha DESC);
END
GO

-- =============================================================================
-- 2. Permiso VER_BITACORA (lo siembra SeedAuth desde la app pero por las dudas)
-- =============================================================================

-- Nota: el alta de permisos la hace SeedData.Inicializar() solo cuando la tabla
-- de Usuario esta vacia. Si tu base ya tiene usuarios, este permiso lo agregamos
-- a mano aca para no requerir un reset.

IF NOT EXISTS (SELECT 1 FROM dbo.Componente WHERE Codigo = 'VER_BITACORA' AND TipoComponente = 'Permiso')
BEGIN
    INSERT INTO dbo.Componente (Nombre, TipoComponente, Codigo, FechaCreacion, Activo)
    VALUES ('Ver Bitacora del sistema', 'Permiso', 'VER_BITACORA', GETDATE(), 1);

    DECLARE @IdPermiso INT = SCOPE_IDENTITY();

    -- Asignar el nuevo permiso a la familia Administrador, si existe.
    DECLARE @IdAdmin INT = (
        SELECT TOP 1 Id FROM dbo.Componente
        WHERE TipoComponente = 'Familia' AND Nombre = 'Administrador'
    );

    IF @IdAdmin IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.FamiliaHijo WHERE FamiliaId = @IdAdmin AND HijoId = @IdPermiso)
        BEGIN
            INSERT INTO dbo.FamiliaHijo (FamiliaId, HijoId) VALUES (@IdAdmin, @IdPermiso);
        END
    END
END
GO
