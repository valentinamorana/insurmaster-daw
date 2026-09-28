-- =============================================================================
-- 005 - Multiidioma: tablas Idioma y Traduccion
-- =============================================================================
-- Que hace:
--   1. Crea la tabla Idioma (catalogo de idiomas; EsDefecto marca el inicial).
--   2. Crea la tabla Traduccion (clave -> texto por idioma, agrupada por modulo).
--
-- Idempotente: se puede correr mas de una vez sin romper nada.
--
-- NO inserta datos ni la patente ABM_IDIOMA: eso lo hace la aplicacion al
-- arrancar (DatosSemilla.SembrarIdiomas), que calcula el DVH de Componente y
-- FamiliaHijo. Insertar la patente por SQL dejaria el arbol de seguridad con
-- una inconsistencia hasta que el webmaster recalculara los digitos.
--
-- Idioma y Traduccion no llevan DVH: son catalogos, igual que Producto o
-- TipoCobertura.
-- =============================================================================

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

-- -----------------------------------------------------------------------------
-- 1. Idioma
-- -----------------------------------------------------------------------------
IF OBJECT_ID('Idioma', 'U') IS NULL
BEGIN
    CREATE TABLE Idioma (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        Codigo              NVARCHAR(5)     NOT NULL,
        Nombre              NVARCHAR(50)    NOT NULL,
        EsDefecto           BIT             NOT NULL CONSTRAINT DF_Idioma_EsDefecto DEFAULT 0,
        FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Idioma_FechaCreacion DEFAULT GETDATE(),
        FechaModificacion   DATETIME        NULL,
        CreadoPor           INT             NULL,
        ModificadoPor       INT             NULL,
        Activo              BIT             NOT NULL CONSTRAINT DF_Idioma_Activo DEFAULT 1,
        CONSTRAINT PK_Idioma PRIMARY KEY (Id),
        CONSTRAINT UQ_Idioma_Codigo UNIQUE (Codigo),
        CONSTRAINT FK_Idioma_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
        CONSTRAINT FK_Idioma_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
    );
END
GO

-- -----------------------------------------------------------------------------
-- 2. Traduccion
-- -----------------------------------------------------------------------------
-- La clave es unica por idioma. Modulo es solo un agrupador para el ABM.
-- Se borra fisicamente (no lleva Activo).
IF OBJECT_ID('Traduccion', 'U') IS NULL
BEGIN
    CREATE TABLE Traduccion (
        Id                  INT             IDENTITY(1,1) NOT NULL,
        IdiomaId            INT             NOT NULL,
        Clave               NVARCHAR(100)   NOT NULL,
        Texto               NVARCHAR(500)   NOT NULL,
        Modulo              NVARCHAR(50)    NULL,
        FechaCreacion       DATETIME        NOT NULL CONSTRAINT DF_Traduccion_FechaCreacion DEFAULT GETDATE(),
        FechaModificacion   DATETIME        NULL,
        CreadoPor           INT             NULL,
        ModificadoPor       INT             NULL,
        CONSTRAINT PK_Traduccion PRIMARY KEY (Id),
        CONSTRAINT UQ_Traduccion_IdiomaClave UNIQUE (IdiomaId, Clave),
        CONSTRAINT FK_Traduccion_Idioma        FOREIGN KEY (IdiomaId)      REFERENCES Idioma(Id),
        CONSTRAINT FK_Traduccion_CreadoPor     FOREIGN KEY (CreadoPor)     REFERENCES Usuario(Id),
        CONSTRAINT FK_Traduccion_ModificadoPor FOREIGN KEY (ModificadoPor) REFERENCES Usuario(Id)
    );

    CREATE INDEX IX_Traduccion_Idioma ON Traduccion(IdiomaId);
END
GO

PRINT '005_idioma_traduccion: tablas Idioma y Traduccion listas. Arrancar la app para sembrar idiomas, traducciones y la patente ABM_IDIOMA.';
GO
