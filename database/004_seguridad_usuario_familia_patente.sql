-- =============================================================================
-- 004 - Seguridad: nomenclatura Usuario / Familia / Patente + integridad
-- =============================================================================
-- Que hace:
--   1. Renombra el tipo de componente hoja: 'Permiso' -> 'Patente'.
--   2. Agrega Componente.EsSistema para blindar las patentes/familias base.
--   3. Agrega DVH a las tres tablas del arbol de seguridad.
--   4. Da de alta las patentes de las pantallas nuevas (ABM_FAMILIA, ABM_PATENTE).
--
-- Idempotente: se puede correr mas de una vez sin romper nada.
--
-- IMPORTANTE: despues de correrlo, entrar como webmaster y usar
-- "Recalcular digitos verificadores" en el dashboard. Las filas de Componente,
-- FamiliaHijo y UsuarioComponente quedan sin DVH hasta ese momento, y el
-- verificador las reporta como inconsistencia (que es exactamente lo que debe
-- hacer ante un DVH faltante).
-- =============================================================================

SET NOCOUNT ON;

-- Componente tiene un indice filtrado (UX_Componente_Codigo ... WHERE Codigo IS
-- NOT NULL) y SQL Server exige QUOTED_IDENTIFIER ON para hacer DML sobre una
-- tabla con indice filtrado. SSMS lo pone en ON solo; sqlcmd arranca en OFF, y
-- ahi el UPDATE de mas abajo muere con el error 1934. Se setea aca para que el
-- script corra igual desde cualquier cliente.
SET QUOTED_IDENTIFIER ON;
GO

-- -----------------------------------------------------------------------------
-- 1. Permiso -> Patente
-- -----------------------------------------------------------------------------
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Componente_TipoComponente')
    ALTER TABLE Componente DROP CONSTRAINT CK_Componente_TipoComponente;
GO

UPDATE Componente SET TipoComponente = 'Patente' WHERE TipoComponente = 'Permiso';
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Componente_TipoComponente')
    ALTER TABLE Componente ADD CONSTRAINT CK_Componente_TipoComponente
        CHECK (TipoComponente IN ('Patente', 'Familia'));
GO

-- -----------------------------------------------------------------------------
-- 2. EsSistema: componentes que el ABM no deja renombrar ni dar de baja
-- -----------------------------------------------------------------------------
IF COL_LENGTH('Componente', 'EsSistema') IS NULL
    ALTER TABLE Componente ADD EsSistema BIT NOT NULL
        CONSTRAINT DF_Componente_EsSistema DEFAULT 0;
GO

UPDATE Componente
   SET EsSistema = 1
 WHERE (TipoComponente = 'Patente' AND Codigo IN (
            'ABM_CLIENTE', 'ABM_VEHICULO', 'COTIZAR', 'EMITIR_POLIZA', 'ENDOSAR_POLIZA',
            'ABM_COBERTURA', 'ABM_FACTOR', 'ABM_PRODUCTO', 'ABM_DESCUENTO',
            'ABM_USUARIO', 'ABM_FAMILIA', 'ABM_PATENTE', 'VER_BITACORA', 'WEBMASTER'))
    OR (TipoComponente = 'Familia' AND Nombre IN (
            'Operador', 'Supervisor', 'Administrador', 'Webmaster'));
GO

-- -----------------------------------------------------------------------------
-- 3. Digito verificador horizontal del arbol de seguridad
-- -----------------------------------------------------------------------------
-- El DVH de Componente cubre la definicion (nombre, tipo, codigo, estado) y el
-- de las tablas de vinculo cubre las aristas: sin esto, alguien con acceso a la
-- base podria auto-asignarse la familia Webmaster con un solo INSERT y el
-- verificador no lo notaria.
IF COL_LENGTH('Componente', 'DVH') IS NULL
    ALTER TABLE Componente ADD DVH NVARCHAR(64) NULL;
GO

IF COL_LENGTH('FamiliaHijo', 'DVH') IS NULL
    ALTER TABLE FamiliaHijo ADD DVH NVARCHAR(64) NULL;
GO

IF COL_LENGTH('UsuarioComponente', 'DVH') IS NULL
    ALTER TABLE UsuarioComponente ADD DVH NVARCHAR(64) NULL;
GO

-- -----------------------------------------------------------------------------
-- 4. Patentes de las pantallas nuevas
-- -----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM Componente WHERE Codigo = 'ABM_FAMILIA')
    INSERT INTO Componente (Nombre, TipoComponente, Codigo, Activo, EsSistema)
    VALUES ('Administracion de Familias', 'Patente', 'ABM_FAMILIA', 1, 1);
GO

IF NOT EXISTS (SELECT 1 FROM Componente WHERE Codigo = 'ABM_PATENTE')
    INSERT INTO Componente (Nombre, TipoComponente, Codigo, Activo, EsSistema)
    VALUES ('Administracion de Patentes', 'Patente', 'ABM_PATENTE', 1, 1);
GO

-- Las patentes nuevas cuelgan de la familia Administrador, igual que el resto
-- de las patentes de administracion.
INSERT INTO FamiliaHijo (FamiliaId, HijoId)
SELECT f.Id, p.Id
  FROM Componente f
 CROSS JOIN Componente p
 WHERE f.TipoComponente = 'Familia' AND f.Nombre = 'Administrador'
   AND p.TipoComponente = 'Patente' AND p.Codigo IN ('ABM_FAMILIA', 'ABM_PATENTE')
   AND NOT EXISTS (SELECT 1 FROM FamiliaHijo fh
                    WHERE fh.FamiliaId = f.Id AND fh.HijoId = p.Id);
GO
