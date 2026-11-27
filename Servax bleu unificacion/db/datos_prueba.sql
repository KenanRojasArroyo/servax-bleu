-- =====================================================================
-- DATOS DE PRUEBA FICTICIOS — Servax Bleu
-- Ejecutar DESPUÉS de Docs/schema.sql, sobre una base recién creada.
-- Todos los nombres, cantidades y lecturas son inventados para pruebas;
-- no corresponden a datos reales de la granja.
-- Los catálogos Sitio, PresentacionAlimento, Nutriente,
-- CategoriaFitoplancton y EstacionMonitoreo ya los carga schema.sql.
-- =====================================================================

-- Corrales (IdSitio 1 = Puerto Escondido, 2 = Bajo Soledad)
INSERT INTO Corral (IdSitio, Nombre, Ubicacion, CapacidadMaxima, FechaInstalacion, Estado, Observaciones) VALUES
(1, 'Corral A1', 'Línea norte', 1200, '2024-03-01', 'Activo', 'Corral de prueba'),
(1, 'Corral A2', 'Línea norte', 1000, '2024-03-15', 'Activo', NULL),
(2, 'Corral B1', 'Línea sur',    900, '2025-01-10', 'Inactivo', 'En mantenimiento (ficticio)');
GO

INSERT INTO Especie (Nombre, NombreCientifico, Tipo, EsToxica, Descripcion, Activo) VALUES
('Atún aleta azul', 'Thunnus orientalis', 'Pez', 0, 'Especie principal de engorda', 1),
('Sardina', 'Sardinops sagax', 'Pez', 0, 'Se usa como carnada', 1),
('Pseudo-nitzschia (prueba)', 'Pseudo-nitzschia sp.', 'Fitoplancton', 1, 'Registro de prueba para la alerta de especie tóxica', 1);
GO

-- Barcos: los dos activos participan en la distribución de carnada
INSERT INTO Barco (Nombre, CapacidadToneladas, Estado, FechaAlta, Observaciones) VALUES
('Barco Prueba 1', 30, 'Activo',   '2024-01-01', NULL),
('Barco Prueba 2', 20, 'Activo',   '2024-06-01', NULL),
('Barco Prueba 3', 15, 'Inactivo', '2023-05-01', 'No participa en el reparto');
GO

INSERT INTO Alimento (IdPresentacionDefault, Nombre, TipoAlimento, UnidadMedida, StockActual, CostoUnitario, Observaciones) VALUES
(2, 'Sardina congelada', 'Carnada', 'kg', 50000, 12.50, NULL),
(1, 'Sardina fresca',    'Carnada', 'kg', 20000, 15.00, NULL);
GO

INSERT INTO InventarioPez (IdCorral, IdEspecie, Cantidad, PesoPromedioKg, Estado, FechaRegistro, Observaciones) VALUES
(1, 1, 450, 38.5, 'Saludable',      '2026-10-01', NULL),
(2, 1, 380, 41.2, 'En observación', '2026-10-01', NULL);
GO

-- Tabla legacy Calidad: la usan la pantalla Monitoreo y el asistente Text-to-SQL
INSERT INTO Calidad (Fecha, Temperatura, Oxigeno, Profundidad) VALUES
('2026-11-01', 19.8, 7.2, 3),
('2026-11-02', 20.4, 6.9, 3),
('2026-11-03', 21.6, 6.1, 3),
('2026-11-04', 22.3, 5.4, 3),
('2026-11-05', 21.1, 4.8, 3),
('2026-11-06', 20.2, 6.7, 20);
GO

INSERT INTO MuestreoAgua (IdCorral, Fecha, Temperatura, Oxigeno, Profundidad, PH, Salinidad, Nutrientes, Irregularidad, Observaciones) VALUES
(1, '2026-11-01', 19.9, 7.0, 3, 8.1, 34.5, NULL, NULL, NULL),
(1, '2026-11-02', 20.6, 6.8, 3, 8.0, 34.6, NULL, NULL, NULL),
(2, '2026-11-02', 21.0, 6.2, 3, 8.2, 34.4, NULL, NULL, NULL);
GO

INSERT INTO CrecimientoAnual (IdCorral, IdEspecie, Anio, PesoPromedioInicial, PesoPromedioFinal, TasaCrecimiento, Observaciones) VALUES
(1, 1, 2025, 18.0, 30.5, 69.44, NULL),
(1, 1, 2026, 30.5, 38.5, 26.23, NULL),
(2, 1, 2026, 25.0, 41.2, 64.80, NULL);
GO

INSERT INTO RegistroAlimentacion (IdCorral, IdAlimento, IdPresentacion, Fecha, CantidadKg, Responsable, Mortalidad, Observaciones) VALUES
(1, 1, 2, '2026-10-05', 1800, 'Operador de prueba', 0, NULL),
(1, 1, 2, '2026-10-20', 1750, 'Operador de prueba', 2, NULL),
(2, 2, 1, '2026-10-12', 1500, 'Operador de prueba', 1, NULL),
(2, 1, 2, '2026-11-03', 1600, 'Operador de prueba', 0, NULL);
GO

INSERT INTO Sensor (NumeroSensor, Marca, IdCorral, ProfundidadInstalacion, Activo) VALUES
('S-001', 'AquaHub',      1, 3,  1),
('S-002', 'BloopTracker', 1, 20, 1),
('S-003', 'AquaHub',      2, 3,  1);
GO

INSERT INTO LecturaSensorCorral (IdCorral, Fecha, Profundidad, MetodoCaptura, IdSensor, Temperatura, OxigenoMgL, SaturacionOxigenoPct) VALUES
(1, '2026-11-05', 3,  'Sensor', 1,    20.8, 6.4, 92),
(1, '2026-11-05', 3,  'Manual', NULL, 20.6, 6.5, NULL),
(1, '2026-11-05', 20, 'Sensor', 2,    18.9, 6.9, 95);
GO

-- Muestreo abiótico con sus 6 nutrientes (IdMuestreo = 1 en una base nueva)
INSERT INTO MuestreoAbiotico (IdSitio, Fecha, Turno, OxigenoDisueltoMgL, TurbidezM, Observaciones) VALUES
(1, '2026-11-05', N'Mañana', 6.8, 9.5, NULL);
GO
INSERT INTO MuestreoNutriente (IdMuestreo, IdNutriente, Valor)
SELECT 1, IdNutriente, v.Valor
FROM Nutriente n
JOIN (VALUES ('Nitritos', 0.020), ('Nitratos', 0.350), ('Silicatos', 1.200),
             ('Hierro', 0.010), ('Amonio', 0.050), ('Fosfatos', 0.300)) v(Nombre, Valor)
  ON v.Nombre = n.Nombre;
GO

INSERT INTO HistorialCorral (IdCorral, Fecha, CantidadPeces, EstadoGeneral, ResumenCalidadAgua, ResumenNutrientes, Observaciones) VALUES
(1, '2026-11-05', 450, 'Estable', 'Temperatura y oxígeno en rango', 'Sin variaciones', NULL);
GO
