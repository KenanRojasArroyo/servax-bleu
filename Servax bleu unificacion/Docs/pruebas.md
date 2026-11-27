# Pruebas

No hay pruebas automatizadas en esta versión (no existe un proyecto de pruebas en la solución). Las pruebas son **manuales**, con los datos de [`db/datos_prueba.sql`](db/datos_prueba.sql) y los archivos de [`ejemplos/`](ejemplos/).

**Cómo registrar:** al ejecutar cada caso, llenar *Resultado obtenido*, *Fecha* y *Evidencia* (nombre de la captura, guardada en `docs/evidencias/`). Un caso sin ejecutar se deja como “No ejecutado”; no se debe marcar como aprobado lo que no se probó.

**Preparación:** base nueva con `db/schema.sql` + `db/datos_prueba.sql`, Ollama con `qwen2.5-coder:7b`, `Web.config` con SMTP válido.

## Casos

| ID | Caso | Pasos | Resultado esperado | Resultado obtenido | Fecha | Evidencia |
|---|---|---|---|---|---|---|
| P-01 | Instalación limpia | Seguir el `README.md` en un equipo sin el proyecto | Abre el Dashboard sin errores | No ejecutado | | |
| P-02 | Dashboard con datos | Abrir `/` | Se ven 4 gráficas con datos de prueba | No ejecutado | | |
| P-03 | Filtrar monitoreo | Monitoreo → Fecha Inicio `2026-11-02`, Fecha Fin `2026-11-04` → Filtrar | Solo 3 lecturas (2, 3 y 4 de noviembre) | No ejecutado | | |
| P-04 | Importar Excel de calidad | Monitoreo → Importar Excel → `monitoreo_calidad_ejemplo.xlsx` → Guardar en SQL | “Se registraron exitosamente 3 lecturas…” y aparecen en la tabla | No ejecutado | | |
| P-05 | Excel sin columnas requeridas | Importar un Excel sin columna de profundidad | “El Excel debe incluir las columnas Temperatura, Oxígeno y Profundidad…”; no se inserta nada | No ejecutado | | |
| P-06 | Asistente: consulta válida | Monitoreo → chip “Oxígeno < 5” | “Consulta procesada”, $\ge 1$ lectura; en *Detalles técnicos* un `SELECT` sobre `Calidad` | No ejecutado | | |
| P-07 | Asistente: intento de modificar | Escribir “Borra todas las lecturas” | “No se pudo procesar” y “Por seguridad solo se permiten consultas de lectura (SELECT).”, o un error de SQL; en ningún caso cambian los datos | No ejecutado | | |
| P-08 | Asistente sin Ollama | Detener Ollama y enviar “Lecturas de hoy” | “No se pudo procesar” con el mensaje “No se pudo conectar con Ollama…”; el resto de la página sigue funcionando | No ejecutado | | |
| P-09 | Asistente fuera de `Calidad` | Preguntar “¿Cuántos peces hay en el Corral A1?” | (Limitación conocida) Las columnas de la tabla aparecen en 0 o “-” | No ejecutado | | |
| P-10 | Alta de corral | Corrales → Nuevo Corral → Nombre “Corral Prueba” → Guardar | “Corral "Corral Prueba" creado correctamente.” | No ejecutado | | |
| P-11 | Corral sin nombre | Nuevo Corral → Guardar sin nombre | “El nombre del corral es obligatorio.” y no se guarda | No ejecutado | | |
| P-12 | Borrar corral con registros | Corral A1 → Eliminar → confirmar | “No se pudo eliminar el corral: tiene registros relacionados…” | No ejecutado | | |
| P-13 | Especie tóxica | Especies → Nueva Especie → marcar “Es tóxica” → Guardar | “Especie "…" creada y marcada como TÓXICA.” | No ejecutado | | |
| P-14 | Importar inventario | Inventario de Peces → Importar Excel → `inventario_peces_ejemplo.xlsx` | “Carga completada: 1 registros insertados, 1 filas omitidas (corral/especie no reconocidos).” | No ejecutado | | |
| P-15 | Lectura manual en rango | Lecturas de Sensores → Nueva Lectura → Corral A2, 3 m, Manual, $20\text{ }^\circ\text{C}$, $6.5\text{ mg/L}$ | “Lectura registrada correctamente.” y no llega correo | No ejecutado | | |
| P-16 | Lectura fuera de rango | Igual, con Oxígeno $4.2\text{ mg/L}$ | Se guarda y llega correo “⚠️ Alerta de sensor — Corral A2 (3 m)” | No ejecutado | | |
| P-17 | Lectura duplicada | Repetir P-15 con los mismos corral, fecha, profundidad y método | (Limitación conocida) Página de error por restricción `UQ_LecturaSensor` | No ejecutado | | |
| P-18 | Sensor obligatorio | Nueva Lectura con método Sensor y sin elegir sensor | “Selecciona el sensor que tomó la lectura.” | No ejecutado | | |
| P-19 | Muestreo abiótico | Muestreos Abióticos → Nuevo Muestreo → Bajo Soledad, Tarde, $\text{O}_2$ $4.5$, nutrientes → Guardar | Se guarda con sus nutrientes y llega correo de oxígeno disuelto | No ejecutado | | |
| P-20 | Registro de alimentación | Registro de Alimentación → Nuevo Registro → Corral A1, Sardina congelada, $1500\text{ kg}$, mortalidad 3 | Se guarda; aparece en el Reporte de Mortalidad del mes | No ejecutado | | |
| P-21 | Distribuir carnada | Distribución de Carnada → Distribuir Carnada → Corral A1, Sardina congelada, $50\text{ t}$ | 2 registros: Barco Prueba 1 = $30.00\text{ t}$, Barco Prueba 2 = $20.00\text{ t}$ | No ejecutado | | |
| P-22 | Distribuir con cantidad 0 | Igual con $0\text{ t}$ | “La cantidad total a distribuir debe ser mayor a cero.” | No ejecutado | | |
| P-23 | Reporte y CSV | Reporte de Mortalidad → Filtrar Corral A1 → Exportar CSV | Se descarga `reporte_mortalidad.csv` con los mismos totales que la pantalla | No ejecutado | | |
| P-24 | Reporte de carnada | Menú → Reporte de Carnada | (Limitación conocida) Error 404 | No ejecutado | | |
| P-25 | Correo de prueba | Abrir `/Home/ProbarCorreo` | Llega el correo “⚠️ Valores fuera del rango - Servax Bleu” | No ejecutado | | |
| P-26 | Importar muestreos de agua | `/MuestreoAgua` → Importar Excel → `muestreo_agua_ejemplo.xlsx` | 2 insertados y un correo resumen con 1 muestreo fuera de rango | No ejecutado | | |

## Comprobación del reparto (P-21)

Con capacidades de $30\text{ t}$ y $20\text{ t}$ (capacidad total $50\text{ t}$) y $50\text{ t}$ a repartir: 
- **Barco 1:** $50 \times \frac{30}{50} = 30.00\text{ t}$
- **Barco 2:** $50 - 30 = 20.00\text{ t}$ (el último recibe el residuo)

Con $47\text{ t}$: 
- **Barco 1:** $47 \times 0.6 = 28.20\text{ t}$
- **Barco 2:** $47 - 28.20 = 18.80\text{ t}$

## Pruebas del manual de usuario

El registro de las personas que probaron el manual (tabla B.7 de la guía) se lleva en el propio manual, en la sección “Prueba del manual”.