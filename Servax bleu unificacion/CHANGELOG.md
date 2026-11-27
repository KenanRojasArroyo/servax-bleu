# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/). Las fechas de versiones anteriores a la 1.0.0 son aproximadas y se reconstruyeron a partir de los comentarios del código y de `Docs/`.

## [1.0.0] — 2026-11-26 (versión de entrega)

### Agregado
- Documentación técnica del sistema: `README.md` en la raíz, `CHANGELOG.md`, `Docs/manual-usuario.pdf` y las guías en `Docs/`: `arquitectura.md`, `base-de-datos.md`, `api.md`, `ia.md`, `pruebas.md`, `seguridad.md` y `decisiones.md`.
- Subcarpeta `Docs/historico-diseno/` con el diagrama editable (`ERD_ServaxBleu.drawio`) y los entregables de diseño previos anonimizados.
- `Docs/db/datos_prueba.sql` con datos ficticios y `Docs/ejemplos/` con tres archivos de Excel para probar las importaciones.
- Comentarios XML (`///`) en las clases y métodos públicos de servicios, conexión y en la lógica de los controladores.

### Corregido
- `Docs/db/schema.sql` no creaba `MuestreoAgua` ni `CrecimientoAnual`, que usan el dashboard y sus módulos; en una instalación limpia el dashboard fallaba. Se agregaron con sus índices correspondientes.
- `Web.config.example` tenía un correo personal en `EmailAlertaDestino`; se reemplazó por un valor de ejemplo.

## [0.4.0] — Unificación de esquemas
- Esquema unificado (`Docs/db/schema.sql`) con las tablas de Calidad de Agua y Alimentación v2: `Sitio`, `Sensor`, `LecturaSensorCorral`, `MuestreoAbiotico`, `MuestreoNutriente`, fitoplancton y cálculo de carga de barco, más 5 vistas.
- Módulos `LecturaSensorCorral` y `MuestreoAbiotico`, que sustituyen la captura de `MuestreoAgua` (el módulo anterior se conserva sin enlace en el menú).
- Importación de Excel para Inventario de Peces y Muestreos de Agua.

## [0.3.0] — Alertas y reportes
- Alertas por correo al guardar un muestreo o lectura fuera de rango (umbrales provisionales).
- Reporte alimentación vs. mortalidad con exportación CSV.
- Distribución de carnada entre barcos con fórmula provisional proporcional a la capacidad.

## [0.2.0] — Asistente Text-to-SQL local
- `TextToSqlService` pasa de la API de Gemini a un modelo local con Ollama (`qwen2.5-coder:7b`).
- Validación de solo lectura antes de ejecutar el SQL generado.

## [0.1.0] — Prototipo de función crítica
- Pantalla de Monitoreo con importador de Excel a la tabla `Calidad`, gráfica y filtro por fechas.
- CRUD de corrales, especies, barcos, alimentos, inventario, crecimiento, historial y registro de alimentación.