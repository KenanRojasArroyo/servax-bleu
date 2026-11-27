# Base de datos

Motor: **Microsoft SQL Server** (T-SQL). Script de creación: [`db/schema.sql`](db/schema.sql). Datos ficticios: [`db/datos_prueba.sql`](db/datos_prueba.sql). El diagrama editable de la fase de diseño está en `historico-diseno/ERD_ServaxBleu.drawio`; este documento describe el esquema **tal como lo crea `schema.sql`**, que es el que usa el código.

> Nota de estado: las tablas de Calidad de Agua y Alimentación v2 (`Sitio`, `Sensor`, `LecturaSensorCorral`, `MuestreoAbiotico`, fitoplancton, `CalculoCargaBarco`…) se diseñaron a partir de las hojas de Excel del cliente; aún falta confirmarlas contra la base de datos de producción de la granja.

## Diagrama entidad-relación

```mermaid
erDiagram
    SITIO |o--o{ CORRAL : agrupa
    SITIO ||--o{ MUESTREOABIOTICO : monitorea
    SITIO ||--o{ MUESTREOFITOPLANCTON : monitorea
    CORRAL ||--o{ INVENTARIOPEZ : contiene
    CORRAL ||--o{ MUESTREOAGUA : registra
    CORRAL ||--o{ CRECIMIENTOANUAL : mide
    CORRAL ||--o{ REGISTROALIMENTACION : recibe
    CORRAL ||--o{ DISTRIBUCIONALIMENTO : recibe_carnada
    CORRAL ||--o{ HISTORIALCORRAL : historia
    CORRAL ||--o{ SENSOR : aloja
    CORRAL ||--o{ LECTURASENSORCORRAL : registra
    CORRAL ||--o{ CALCULOCARGABARCOCORRAL : recibe
    SENSOR |o--o{ LECTURASENSORCORRAL : captura
    ESPECIE ||--o{ INVENTARIOPEZ : clasifica
    ESPECIE ||--o{ CRECIMIENTOANUAL : clasifica
    ALIMENTO ||--o{ REGISTROALIMENTACION : usado_en
    ALIMENTO ||--o{ DISTRIBUCIONALIMENTO : distribuido
    ALIMENTO ||--o{ CALCULOCARGABARCO : cargado
    PRESENTACIONALIMENTO |o--o{ ALIMENTO : default
    PRESENTACIONALIMENTO |o--o{ REGISTROALIMENTACION : presentada_como
    PRESENTACIONALIMENTO ||--o{ CALCULOCARGABARCO : en
    BARCO ||--o{ DISTRIBUCIONALIMENTO : transporta
    BARCO ||--o{ CALCULOCARGABARCO : carga
    CALCULOCARGABARCO ||--o{ CALCULOCARGABARCOCORRAL : desglosa
    MUESTREOABIOTICO ||--o{ MUESTREONUTRIENTE : mide
    NUTRIENTE ||--o{ MUESTREONUTRIENTE : catalogo
    ESTACIONMONITOREO ||--o{ MUESTREOFITOPLANCTON : ubica
    MUESTREOFITOPLANCTON ||--o{ MUESTREOFITOPLANCTONCATEGORIA : desglosa
    CATEGORIAFITOPLANCTON ||--o{ MUESTREOFITOPLANCTONCATEGORIA : clasifica
    CALIDAD {
        int id PK
        date Fecha
        float Temperatura
        float Oxigeno
        float Profundidad
    }
```

`CALIDAD` no tiene relaciones: es la tabla original del prototipo de importación de Excel y no está ligada a ningún corral. GitHub dibuja el diagrama Mermaid directamente; para exportarlo como imagen se puede pegar en <https://mermaid.live>.

## Llaves, restricciones e índices

- Todas las llaves primarias simples son `INT IDENTITY(1,1)`.
- Llaves primarias compuestas: `MuestreoNutriente (IdMuestreo, IdNutriente)`, `MuestreoFitoplanctonCategoria (IdMuestreoFito, IdCategoria)`, `CalculoCargaBarcoCorral (IdCalculo, IdCorral)`.
- Las llaves foráneas no tienen `ON DELETE CASCADE`: borrar un corral, especie, barco o alimento con registros relacionados falla, y la aplicación muestra el aviso “No se pudo eliminar…”.
- Restricciones de unicidad: `UQ_LecturaSensor (IdCorral, Fecha, Profundidad, MetodoCaptura)` y `UQ_MuestreoAbiotico (IdSitio, Fecha, Turno)`; además `Nombre` es único en los catálogos `Sitio`, `PresentacionAlimento`, `Nutriente`, `CategoriaFitoplancton` y `EstacionMonitoreo`.
- `CHECK`: `LecturaSensorCorral.MetodoCaptura IN ('Sensor','Manual')`, `MuestreoAbiotico.Turno IN ('Mañana','Tarde','Noche')`, `CalculoCargaBarcoCorral.ReporteBuceoAjuste IN ('Subir','Bajar','Sin cambio')`.

| Índice | Tabla y columnas | Para qué |
|---|---|---|
| `idx_RegistroAlimentacion_Corral_Fecha` | `RegistroAlimentacion (IdCorral, Fecha)` | Reporte de mortalidad y filtros por corral |
| `idx_LecturaSensor_Corral_Fecha` | `LecturaSensorCorral (IdCorral, Fecha)` | Listado de lecturas por corral |
| `idx_MuestreoAgua_Corral_Fecha` | `MuestreoAgua (IdCorral, Fecha)` | Listado y dashboard |

## Vistas

Las vistas se incluyen en el prompt del asistente para que prefiera consultas ya preparadas.

| Vista | Devuelve |
|---|---|
| `vw_CalidadAguaSitio` | Un renglón por muestreo abiótico con los 6 nutrientes en columnas (pivote) |
| `vw_LecturaSensorVsManual` | Por corral, fecha y profundidad: temperatura y O₂ del sensor junto a los manuales |
| `vw_AbioticoFitoplancton` | Promedio diario de O₂ y turbidez por sitio con la abundancia de fitoplancton del mismo día |
| `vw_ConsumoAlimentoCorral` | Alimentación con nombres de corral, alimento y presentación, y mortalidad |
| `vw_CargaBarcoCalculada` | Carga de barco con peso estimado = bolsas × peso por bolsa |

## Catálogos precargados por `schema.sql`

| Tabla | Valores |
|---|---|
| `Sitio` | Puerto Escondido, Bajo Soledad, Altamar y Sauzal |
| `PresentacionAlimento` | Fresco, Congelado (peso por bolsa en 0, pendiente) |
| `Nutriente` | Nitritos, Nitratos, Silicatos, Hierro, Amonio, Fosfatos (mg/L) |
| `CategoriaFitoplancton` | Dinoflagelados, Silicoflagelados, Diatomeas |
| `EstacionMonitoreo` | 1, 2, 3, 4, 5, El Sauzal |

## Diccionario de datos

Generado a partir de `schema.sql`. “Obligatorio = Sí” significa `NOT NULL`.

### Calidad

Lecturas sueltas de temperatura, oxígeno y profundidad (sin corral). Legacy; la usan Monitoreo y el asistente.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| id | INT IDENTITY | Sí | PK | Identificador de la lectura | 1 |
| Fecha | DATE | Sí |  | Día de la lectura | 2026-11-05 |
| Temperatura | FLOAT | No |  | Temperatura del agua en °C | 20.8 |
| Oxigeno | FLOAT | No |  | Oxígeno disuelto en mg/L | 6.4 |
| Profundidad | FLOAT | No |  | Profundidad de la medición en metros | 3 |

### Sitio

Catálogo de sitios de cultivo.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdSitio | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(100) | Sí |  | Nombre del sitio de cultivo (catálogo). Único | Puerto Escondido |

### PresentacionAlimento

Catálogo de presentaciones (Fresco, Congelado).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdPresentacion | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(30) | Sí |  | Presentación del alimento. Único | Congelado |
| PesoPromedioPorBolsaKg | DECIMAL(8,3) | Sí |  | Peso promedio de una bolsa, en kg (se carga en 0; pendiente de dato real) | 0 |

### Especie

Especies registradas (peces y fitoplancton).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdEspecie | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(100) | Sí |  | Nombre común de la especie | Atún aleta azul |
| NombreCientifico | VARCHAR(150) | No |  | Nombre científico | Thunnus orientalis |
| Tipo | VARCHAR(50) | No |  | Tipo de organismo | Pez |
| EsToxica | BIT | Sí |  | 1 si la especie es tóxica (muestra aviso al darla de alta) (por defecto 0) | 0 |
| Descripcion | VARCHAR(500) | No |  | Descripción libre | Especie principal de engorda |
| Activo | BIT | Sí |  | 1 = activo, 0 = inactivo (por defecto 1) | 1 |

### Barco

Barcos alimentadores.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdBarco | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(100) | Sí |  | Nombre del barco | Barco Prueba 1 |
| CapacidadToneladas | DECIMAL(10,2) | Sí |  | Capacidad de carga del barco en toneladas; base del reparto de carnada | 30 |
| Estado | VARCHAR(50) | No |  | 'Activo' o 'Inactivo'. Solo los activos participan en la distribución | Activo |
| FechaAlta | DATE | No |  | Fecha en que se dio de alta | 2024-01-01 |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Embarcación de flota norte |

### Nutriente

Catálogo de los 6 nutrientes medidos.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdNutriente | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(50) | Sí |  | Nitritos, Nitratos, Silicatos, Hierro, Amonio o Fosfatos. Único | Nitratos |
| UnidadMedida | VARCHAR(20) | Sí |  | Unidad de medida (por defecto 'mg/L') | mg/L |

### CategoriaFitoplancton

Catálogo de categorías de fitoplancton.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdCategoria | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(50) | Sí |  | Dinoflagelados, Silicoflagelados o Diatomeas. Único | Diatomeas |

### EstacionMonitoreo

Catálogo de estaciones de muestreo de fitoplancton.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdEstacion | INT IDENTITY | Sí | PK | Identificador único | 1 |
| Nombre | VARCHAR(50) | Sí |  | Punto físico de muestreo ('1' a '5' o 'El Sauzal'). Único | El Sauzal |

### Corral

Corrales de engorda.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdCorral | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdSitio | INT | No | FK → Sitio.IdSitio | Identificador de Sitio | 1 |
| Nombre | VARCHAR(100) | Sí |  | Nombre visible en pantallas y listas | Corral A1 |
| Ubicacion | VARCHAR(150) | No |  | Referencia de ubicación del corral | Línea norte |
| CapacidadMaxima | DECIMAL(10,2) | No |  | Capacidad máxima del corral | 1200 |
| FechaInstalacion | DATE | No |  | Fecha de instalación | 2024-03-01 |
| Estado | VARCHAR(50) | No |  | 'Activo' o 'Inactivo' | Activo |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Corral de engorda principal |

### Alimento

Alimentos y carnada.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdAlimento | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdPresentacionDefault | INT | No | FK → PresentacionAlimento.IdPresentacion | Identificador de PresentacionAlimento | 1 |
| Nombre | VARCHAR(100) | Sí |  | Nombre del alimento | Sardina congelada |
| TipoAlimento | VARCHAR(50) | No |  | Tipo de alimento | Carnada |
| UnidadMedida | VARCHAR(20) | No |  | Unidad de medida | kg |
| StockActual | DECIMAL(10,2) | Sí |  | Existencia actual (por defecto 0) | 50000 |
| CostoUnitario | DECIMAL(10,2) | No |  | Costo por unidad | 12.50 |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Lote en cámara frigorífica 2 |

### InventarioPez

Conteos de peces por corral y especie.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdInventario | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| IdEspecie | INT | Sí | FK → Especie.IdEspecie | Identificador de Especie | 1 |
| Cantidad | INT | Sí |  | Número de peces (por defecto 0) | 450 |
| PesoPromedioKg | DECIMAL(10,2) | No |  | Peso promedio por pez en kg | 38.5 |
| Estado | VARCHAR(50) | No |  | Estado de salud: 'Saludable' o 'En observación' | Saludable |
| FechaRegistro | DATE | Sí |  | Fecha del conteo (por defecto GETDATE()) | 2026-10-01 |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Conteo posterior a transferencia |

### MuestreoAgua

Muestreos de agua por corral (modelo anterior). Alimenta el dashboard.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdMuestreo | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| Fecha | DATE | Sí |  | Fecha del registro (por defecto GETDATE()) | 2026-11-05 |
| Temperatura | FLOAT | No |  | Temperatura del agua en °C | 20.8 |
| Oxigeno | FLOAT | No |  | Oxígeno disuelto en mg/L | 6.4 |
| Profundidad | FLOAT | No |  | Profundidad de la medición en metros | 3 |
| PH | FLOAT | No |  | pH del agua | 8.1 |
| Salinidad | FLOAT | No |  | Salinidad en ppt | 34.5 |
| Nutrientes | VARCHAR(200) | No |  | Texto libre de nutrientes (modelo anterior) | — |
| Irregularidad | VARCHAR(200) | No |  | Irregularidad observada; si tiene texto se dispara alerta | Agua turbia |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Muestreo matutino sin oleaje |

### CrecimientoAnual

Peso inicial y final por año, corral y especie.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdCrecimiento | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| IdEspecie | INT | Sí | FK → Especie.IdEspecie | Identificador de Especie | 1 |
| Anio | INT | Sí |  | Año del periodo de crecimiento | 2026 |
| PesoPromedioInicial | DECIMAL(10,2) | No |  | Peso promedio al inicio del año, kg | 30.5 |
| PesoPromedioFinal | DECIMAL(10,2) | No |  | Peso promedio al final del año, kg | 38.5 |
| TasaCrecimiento | FLOAT | No |  | % de crecimiento; si se deja vacía se calcula (final − inicial) / inicial × 100 | 26.23 |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Biometría de cierre de ciclo |

### RegistroAlimentacion

Alimento entregado y mortalidad por día y corral.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdRegistro | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| IdAlimento | INT | Sí | FK → Alimento.IdAlimento | Identificador de Alimento | 1 |
| IdPresentacion | INT | No | FK → PresentacionAlimento.IdPresentacion | Identificador de PresentacionAlimento | 1 |
| Fecha | DATE | Sí |  | Fecha del registro (por defecto GETDATE()) | 2026-11-05 |
| CantidadKg | DECIMAL(10,2) | Sí |  | Kilos de alimento entregados | 1800 |
| Responsable | VARCHAR(100) | No |  | Persona que registró la alimentación | Operador de prueba |
| Mortalidad | INT | Sí |  | Peces muertos reportados ese día (por defecto 0) | 2 |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Ración matutina completa |

### DistribucionAlimento

Reparto de carnada por barco hacia un corral.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdDistribucion | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdBarco | INT | Sí | FK → Barco.IdBarco | Identificador de Barco | 1 |
| IdAlimento | INT | Sí | FK → Alimento.IdAlimento | Identificador de Alimento | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| Fecha | DATETIME | Sí |  | Fecha del registro (por defecto GETDATE()) | 2026-11-05 |
| CantidadToneladas | DECIMAL(10,2) | Sí |  | Toneladas asignadas a ese barco | 18.00 |
| FormulaAplicada | VARCHAR(200) | No |  | Texto que indica la fórmula usada en el reparto | Proporcional a CapacidadToneladas (placeholder…) |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Despacho turno mañana |

### Sensor

Sensores instalados en cada corral.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdSensor | INT IDENTITY | Sí | PK | Identificador único | 1 |
| NumeroSensor | VARCHAR(20) | Sí |  | Identificador del sensor | S-001 |
| Marca | VARCHAR(50) | Sí |  | Marca o sistema del sensor | AquaHub |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| ProfundidadInstalacion | DECIMAL(5,2) | Sí |  | Profundidad a la que está instalado, m | 3 |
| Activo | BIT | Sí |  | 1 = activo, 0 = inactivo (por defecto 1) | 1 |

### LecturaSensorCorral

Lecturas por corral, profundidad y método (sensor o manual).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdLectura | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| Fecha | DATE | Sí |  | Fecha del registro | 2026-11-05 |
| Profundidad | DECIMAL(5,2) | Sí |  | Profundidad de la lectura: 3 o 20 m | 3 |
| MetodoCaptura | VARCHAR(20) | Sí |  | 'Sensor' o 'Manual' | Sensor |
| IdSensor | INT | No | FK → Sensor.IdSensor | Identificador de Sensor | 1 |
| Temperatura | FLOAT | No |  | Temperatura del agua en °C | 20.8 |
| OxigenoMgL | FLOAT | No |  | Oxígeno disuelto en mg/L | 6.4 |
| SaturacionOxigenoPct | FLOAT | No |  | Saturación de oxígeno en % | 92 |

Restricción: `CONSTRAINT UQ_LecturaSensor UNIQUE (IdCorral, Fecha, Profundidad, MetodoCaptura)`.

### MuestreoAbiotico

Muestreo por sitio, fecha y turno.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdMuestreo | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdSitio | INT | Sí | FK → Sitio.IdSitio | Identificador de Sitio | 1 |
| Fecha | DATE | Sí |  | Fecha del registro | 2026-11-05 |
| Turno | VARCHAR(10) | Sí |  | 'Mañana', 'Tarde' o 'Noche' | Mañana |
| OxigenoDisueltoMgL | DECIMAL(6,2) | No |  | Oxígeno disuelto, mg/L (alerta si < 5) | 6.8 |
| TurbidezM | DECIMAL(6,2) | No |  | Turbidez (disco Secchi) en metros | 9.5 |
| Observaciones | VARCHAR(300) | No |  | Notas libres | Corriente moderada del noroeste |

Restricción: `CONSTRAINT UQ_MuestreoAbiotico UNIQUE (IdSitio, Fecha, Turno)`.

### MuestreoNutriente

Valor de cada nutriente en un muestreo abiótico.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdMuestreo | INT | Sí | PK, FK → MuestreoAbiotico.IdMuestreo | Identificador de MuestreoAbiotico | 1 |
| IdNutriente | INT | Sí | PK, FK → Nutriente.IdNutriente | Identificador de Nutriente | 1 |
| Valor | DECIMAL(8,3) | No |  | Valor medido del nutriente, mg/L | 0.350 |

### MuestreoFitoplancton

Muestreos de fitoplancton (sin pantalla todavía).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdMuestreoFito | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdSitio | INT | Sí | FK → Sitio.IdSitio | Identificador de Sitio | 1 |
| IdEstacion | INT | Sí | FK → EstacionMonitoreo.IdEstacion | Identificador de EstacionMonitoreo | 1 |
| Fecha | DATE | Sí |  | Fecha del registro | 2026-11-05 |
| AbundanciaTotalCelulasL | DECIMAL(14,2) | No |  | Abundancia total, células/L | 12000 |
| Especie | VARCHAR(100) | No |  | Especie de fitoplancton dominante | Pseudo-nitzschia |
| Observaciones | VARCHAR(300) | No |  | Notas libres | Muestra superficial a 1 m |

### MuestreoFitoplanctonCategoria

Abundancia por categoría de un muestreo de fitoplancton (sin pantalla).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdMuestreoFito | INT | Sí | PK, FK → MuestreoFitoplancton.IdMuestreoFito | Identificador de MuestreoFitoplancton | 1 |
| IdCategoria | INT | Sí | PK, FK → CategoriaFitoplancton.IdCategoria | Identificador de CategoriaFitoplancton | 1 |
| AbundanciaCelulasL | DECIMAL(14,2) | No |  | Abundancia de la categoría, células/L | 4000 |

### CalculoCargaBarco

Cálculo de carga por bolsas (sin pantalla).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdCalculo | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdBarco | INT | Sí | FK → Barco.IdBarco | Identificador de Barco | 1 |
| IdAlimento | INT | Sí | FK → Alimento.IdAlimento | Identificador de Alimento | 1 |
| IdPresentacion | INT | Sí | FK → PresentacionAlimento.IdPresentacion | Identificador de PresentacionAlimento | 1 |
| Fecha | DATE | Sí |  | Fecha del registro | 2026-11-05 |
| NumeroBolsas | INT | Sí |  | Bolsas cargadas | 120 |
| Observaciones | VARCHAR(300) | No |  | Notas libres | Carga verificada en muelle |

### CalculoCargaBarcoCorral

Toneladas asignadas por corral en un cálculo de carga (sin pantalla).

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdCalculo | INT | Sí | PK, FK → CalculoCargaBarco.IdCalculo | Identificador de CalculoCargaBarco | 1 |
| IdCorral | INT | Sí | PK, FK → Corral.IdCorral | Identificador de Corral | 1 |
| ToneladasAsignadas | DECIMAL(10,3) | Sí |  | Toneladas asignadas al corral | 2.500 |
| ReporteBuceoAjuste | VARCHAR(20) | No |  | Ajuste según reporte de buceo: 'Subir', 'Bajar' o 'Sin cambio' | Sin cambio |
| Observaciones | VARCHAR(300) | No |  | Notas libres | Sin ajuste por reporte de buceo |

### HistorialCorral

Fotografía (snapshot) del estado de un corral en una fecha.

| Campo | Tipo | Obligatorio | Llave | Significado | Ejemplo |
|---|---|---|---|---|---|
| IdHistorial | INT IDENTITY | Sí | PK | Identificador único | 1 |
| IdCorral | INT | Sí | FK → Corral.IdCorral | Identificador de Corral | 1 |
| Fecha | DATETIME | Sí |  | Fecha del registro (por defecto GETDATE()) | 2026-11-05 |
| CantidadPeces | INT | No |  | Peces en el corral en ese momento | 450 |
| EstadoGeneral | VARCHAR(50) | No |  | Estado general del corral | Estable |
| ResumenCalidadAgua | VARCHAR(200) | No |  | Resumen de calidad de agua | Temperatura y oxígeno en rango |
| ResumenNutrientes | VARCHAR(200) | No |  | Resumen de nutrientes | Sin variaciones |
| Observaciones | VARCHAR(500) | No |  | Notas libres | Cierre semanal sin novedades |