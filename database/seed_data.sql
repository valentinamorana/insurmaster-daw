/*
================================================================================
  CotizadorSeguros - Seed de catalogos
================================================================================
  Asume:
   - DDL ya ejecutado.
   - Usuarios y permisos los crea SeedData.Inicializar() desde la aplicacion
     (necesita BCrypt para hashear passwords).
================================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- =============================================================================
-- PRODUCTOS
-- =============================================================================
INSERT INTO Producto (Nombre, TipoSeguro, PrimaBase, EdadMinima, EdadMaxima, AnioMinimoVehiculo, Descripcion) VALUES
    ('Auto Particular Basico',  'AUTO_PARTICULAR',  10000.00, 18, 75, 1990, 'Cobertura de uso personal'),
    ('Auto Particular Premium', 'AUTO_PARTICULAR',  18000.00, 21, 70, 2000, 'Cobertura ampliada con asistencia 24hs'),
    ('Auto Comercial',          'AUTO_COMERCIAL',   25000.00, 21, 70, 2005, 'Para uso comercial / flotas'),
    ('Moto Particular',         'MOTO',              7000.00, 18, 65, 1995, 'Motovehiculos hasta 600cc'),
    ('Auto Joven Conductor',    'AUTO_PARTICULAR',  14000.00, 18, 25, 2010, 'Para conductores menores de 25');

-- =============================================================================
-- TIPOS DE COBERTURA
-- =============================================================================
INSERT INTO TipoCobertura (Nombre, Tipo, PorcentajePrima, MontoFijo, Franquicia, LimiteCobertura, SumaAsegurada, PrimaBase, Descripcion) VALUES
    ('Responsabilidad Civil',       1,  0.00, NULL,    NULL,        500000.00,  500000.00,  8000.00, 'Cobertura minima obligatoria, danos a terceros'),
    ('Terceros Completos',          2, 30.00, NULL,    50000.00,   1500000.00, 1500000.00, 18000.00, 'Terceros + robo, incendio y destruccion total'),
    ('Todo Riesgo',                 3, 65.00, NULL,    80000.00,   3000000.00, 3000000.00, 35000.00, 'Cobertura integral con franquicia'),
    ('Todo Riesgo Sin Franquicia',  3, 95.00, NULL,        0.00,   3000000.00, 3000000.00, 50000.00, 'Cobertura integral total sin franquicia');

-- =============================================================================
-- FACTORES DE RIESGO
--   Tipo: 1=Edad, 2=Zona, 3=AntiguedadVehiculo, 4=TipoVehiculo, 5=Antecedentes, 6=Historial
-- =============================================================================
INSERT INTO FactorRiesgo (Tipo, Clave, Multiplicador, Descripcion) VALUES
    -- Edad del cliente
    (1, '18-20',    1.5000, 'Conductor muy joven'),
    (1, '21-24',    1.3000, 'Conductor joven'),
    (1, '25-29',    1.1000, 'Conductor en etapa inicial'),
    (1, '30-44',    1.0000, 'Conductor con experiencia'),
    (1, '45-64',    0.9000, 'Conductor maduro'),
    (1, '65+',      1.2000, 'Conductor mayor'),
    -- Zona (CodigoPostal)
    (2, 'CABA',     1.3000, 'Capital Federal'),
    (2, 'GBA',      1.2000, 'Gran Buenos Aires'),
    (2, 'INTERIOR', 1.0000, 'Interior del pais'),
    (2, 'RURAL',    0.8000, 'Zona rural'),
    -- Antiguedad del vehiculo (anios)
    (3, '0-2',      0.9000, 'Vehiculo casi nuevo'),
    (3, '3-5',      1.0000, 'Antiguedad estandar'),
    (3, '6-10',     1.1000, 'Vehiculo de uso medio'),
    (3, '11-15',    1.3000, 'Antiguedad alta'),
    (3, '16+',      1.5000, 'Vehiculo antiguo'),
    -- Tipo de vehiculo
    (4, 'SEDAN',     1.0000, 'Sedan estandar'),
    (4, 'FAMILIAR',  1.0000, 'Vehiculo familiar'),
    (4, 'SUV',       1.2000, 'SUV / Crossover'),
    (4, 'CAMIONETA', 1.2000, 'Pick-up / Camioneta'),
    (4, 'COMERCIAL', 1.3000, 'Vehiculo comercial'),
    (4, 'DEPORTIVO', 1.4000, 'Deportivo / Coupe'),
    (4, 'COUPE',     1.4000, 'Coupe deportivo'),
    (4, 'PREMIUM',   1.5000, 'Vehiculo premium'),
    (4, 'LUJO',      1.5000, 'Vehiculo de lujo'),
    (4, 'MOTO',      1.8000, 'Motovehiculo'),
    -- Antecedentes (cantidad de siniestros)
    (5, '0',         0.9000, 'Sin siniestros'),
    (5, '1',         1.2000, '1 siniestro'),
    (5, '2',         1.4000, '2 siniestros'),
    (5, '3',         1.6000, '3 siniestros'),
    (5, '4+',        2.0000, '4 o mas siniestros'),
    -- Historial (antecedentes negativos generales)
    (6, 'LIMPIO',    0.9500, 'Historial sin observaciones'),
    (6, 'CON_OBS',   1.1000, 'Historial con observaciones');

-- =============================================================================
-- DESCUENTOS
-- =============================================================================
INSERT INTO Descuento (Codigo, Nombre, Tipo, Valor, ValorExtra, MontoMinimo, FechaInicioVigencia, FechaFinVigencia, RequiereAprobacion, Descripcion) VALUES
    ('BUEN_CONDUCTOR',    'Buen Conductor',         'PORCENTAJE',  10.00, NULL,    NULL,    NULL, NULL, 0, '10% para clientes >=25 anios sin siniestros'),
    ('VEHICULO_NUEVO',    'Vehiculo Nuevo',         'PORCENTAJE',   8.00, NULL,    NULL,    NULL, NULL, 0, '8% si el vehiculo tiene menos de 2 anios'),
    ('CLIENTE_ANTIGUO',   'Cliente Antiguo',        'PORCENTAJE',   5.00, NULL,    NULL,    NULL, NULL, 0, '5% para clientes con mas de 2 anios en la cartera'),
    ('PAGO_ANUAL',        'Pago Anual',             'PORCENTAJE',  12.00, NULL,    NULL,    NULL, NULL, 0, '12% por pago en una sola cuota anual'),
    ('PRIMA_ALTA',        'Prima Alta Escalonada',  'ESCALONADO',   5.00, 8.00, 50000.00,   NULL, NULL, 0, '5% base, 8% adicional si prima >= $100000'),
    ('MULTIPLES_VEH',     'Flota Multi-Vehiculo',   'PORCENTAJE',   7.00, NULL,    NULL,    NULL, NULL, 0, '7% si la cotizacion incluye 3 o mas vehiculos'),
    ('CLIENTE_NUEVO',     'Cliente Nuevo',          'MONTO_FIJO',2500.00, NULL,    NULL,    NULL, NULL, 0, '$2500 fijos para clientes recien registrados'),
    ('VEHICULO_ALARMA',   'Vehiculo con Alarma',    'PORCENTAJE',   4.00, NULL,    NULL,    NULL, NULL, 1, '4% si el vehiculo tiene alarma certificada (requiere aprobacion)');

COMMIT TRANSACTION;
GO

-- Listo. Despues correr la app: SeedData.Inicializar() crea usuarios + permisos.
PRINT 'Seed de catalogos completo. Ejecutar la app para crear usuarios y permisos.';
GO
