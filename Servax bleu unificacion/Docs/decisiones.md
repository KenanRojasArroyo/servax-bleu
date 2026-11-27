# Decisiones técnicas

## D-1. Modelo de IA local (Ollama + Qwen2.5-Coder 7B) en lugar de una API en la nube

* **Problema:** el asistente necesita un modelo que escriba SQL a partir de preguntas en español. La primera versión usaba la API de Gemini.
* **Alternativas:** API de Gemini u OpenAI (mejor calidad, pero los datos operativos de la granja salen a un tercero, genera costo por consulta y dependencia de internet); modelo local con Ollama; reportes fijos sin IA.
* **Elección:** Ollama con `qwen2.5-coder:7b`, especializado en código, corriendo en el mismo equipo.
* **Consecuencia:** cero costo por consulta y los datos no salen de la granja; a cambio, el equipo necesita unos $16\text{ GB}$ de RAM, la primera respuesta es lenta y la calidad depende de un modelo pequeño. El modelo se cambia desde `Web.config`.

## D-2. ADO.NET con SQL escrito a mano en lugar de Entity Framework

* **Problema:** acceder a SQL Server desde ASP.NET MVC 5.
* **Alternativas:** Entity Framework 6 (menos código, migraciones), Dapper, ADO.NET directo.
* **Elección:** ADO.NET (`SqlConnection`, `SqlCommand` parametrizado) dentro de cada controlador, con la clase `Conexion` como único punto de configuración.
* **Consecuencia:** control total del SQL y el mismo estilo que la consulta que genera la IA; el equipo ya lo conocía de otras materias. A cambio hay código repetido (mapeo manual de lectores en cada controlador) y el esquema solo se mantiene con scripts (`schema.sql`), sin migraciones.

## D-3. Solo lectura para el asistente, en dos capas

* **Problema:** un modelo de lenguaje puede “alucinar” y generar `DELETE` o `UPDATE`, y el objetivo del sistema es reducir errores en los datos, no agregar otra fuente de errores.
* **Alternativas:** confiar únicamente en la instrucción del prompt; validar el texto antes de ejecutar; usar un usuario de base de datos de solo lectura.
* **Elección:** prompt que prohíbe escribir + `ValidarSoloLectura`, que rechaza el SQL si contiene palabras de escritura antes de ejecutar.
* **Consecuencia:** se bloquean los casos evidentes, pero el filtro por texto produce falsos positivos y no es una garantía absoluta. Queda pendiente la tercera capa (usuario `db_datareader`), que es la protección definitiva.

## D-4. Reglas de negocio provisionales, aisladas y declaradas

* **Problema:** el cliente aún no confirma la fórmula de reparto de carnada ni los rangos “normales” de calidad del agua, pero las funciones de distribución y alertas eran requerimientos prioritarios (RF-08, alertas).
* **Alternativas:** esperar la confirmación sin implementar; implementar con valores fijos sin aviso; implementar con valores provisionales visibles.
* **Elección:** reparto proporcional a la capacidad de cada barco en un solo método (`CalcularDistribucion`) y umbrales como constantes al inicio de cada controlador, con comentarios en el código, texto en la pantalla de Distribuir, en el campo `FormulaAplicada` y en el pie de los correos indicando que son provisionales.
* **Consecuencia:** las funciones se pueden probar y demostrar hoy; cuando el cliente confirme, basta con modificar un método o unas constantes. El riesgo es que alguien tome los valores como definitivos, por eso se repite el aviso en el `README.md` y en el manual de usuario.

## D-5. Nuevo modelo de calidad de agua sin borrar el anterior

* **Problema:** las hojas reales del cliente miden calidad de agua de dos formas: por **sitio y turno** con 6 nutrientes, y por **corral y profundidad** con sensor o a mano. La tabla original `MuestreoAgua` (y antes `Calidad`) mezclaba ambas cosas.
* **Alternativas:** modificar `MuestreoAgua`; crear tablas nuevas y migrar; crear tablas nuevas y conservar las anteriores.
* **Elección:** tablas nuevas `MuestreoAbiotico` + `MuestreoNutriente` y `LecturaSensorCorral` con sus propios controladores, conservando `Calidad` (Monitoreo y asistente) y `MuestreoAgua` (dashboard) para no romper lo que ya funcionaba antes de la entrega.
* **Consecuencia:** el modelo nuevo refleja cómo se capturan los datos en campo, con restricciones de unicidad y nutrientes normalizados. A cambio, hoy coexisten tres lugares con datos de calidad que no se comunican entre sí. Trabajo pendiente: que el dashboard, Monitoreo y el asistente lean de las tablas nuevas, y retirar las anteriores.