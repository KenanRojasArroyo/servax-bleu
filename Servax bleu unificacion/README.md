# Servax Bleu — Sistema de gestión acuícola con asistente Text-to-SQL

Aplicación web (ASP.NET MVC 5) que concentra en una sola base de datos SQL Server los registros de corrales, peces, calidad del agua, alimentación y barcos de una granja de engorda de atún en Ensenada, B. C. Está pensada para el personal de Operaciones de Granja y de Control de Calidad, que hoy captura esos datos en varias hojas de Excel. Incluye un asistente que responde preguntas en lenguaje natural usando un modelo de IA que corre en el propio equipo (Ollama).

Proyecto final de *Tecnologías Emergentes para el Desarrollo de Soluciones* (UABC FIAD, grupo 952, 2026-2).

> **Versión documentada:** 1.0.0 (ver [CHANGELOG.md](CHANGELOG.md)). Esta documentación describe el código tal como está en este repositorio; lo simulado, parcial o pendiente se indica en la tabla siguiente.

---

## Estado de funciones y limitaciones

| Función | Estado | Nota |
|---|---|---|
| Dashboard operativo (4 gráficas) | Funcional | Lee `MuestreoAgua`, `InventarioPez`, `CrecimientoAnual` y `RegistroAlimentacion` |
| Monitoreo de calidad (tabla, gráfica y filtro por fechas) | Funcional | Usa la tabla `Calidad` (temperatura, oxígeno, profundidad) |
| Importar lecturas de calidad desde Excel | Funcional | Requiere columnas Temperatura, Oxígeno y Profundidad; Fecha es opcional |
| Asistente de datos (Text-to-SQL) | Parcial | Solo genera `SELECT`. La tabla de resultados únicamente muestra las columnas `id`, `Fecha`, `Temperatura`, `Oxigeno` y `Profundidad`; si la pregunta es sobre otra tabla, esas columnas aparecen en 0 o “-”. Requiere Ollama encendido |
| Corrales, Especies, Barcos, Alimentos (alta, edición, baja) | Funcional | No permite borrar si hay registros relacionados (se muestra un mensaje) |
| Inventario de peces | Funcional | Incluye importación desde Excel |
| Lecturas de sensores por corral | Funcional | Distingue lectura de sensor y manual; profundidad de 3 m o 20 m |
| Muestreos abióticos por sitio (oxígeno, turbidez y 6 nutrientes) | Funcional | Se guarda en una transacción (cabecera + nutrientes) |
| Muestreos de agua por corral (`/MuestreoAgua`) | Funcional, sin enlace | Módulo anterior; no aparece en el menú, se abre escribiendo la ruta. Incluye importación desde Excel |
| Crecimiento anual | Funcional | Calcula la tasa de crecimiento si se dejó vacía |
| Historial de corrales | Funcional | Solo alta y baja; no tiene edición |
| Registro de alimentación y mortalidad | Funcional | |
| Distribución de carnada entre barcos | Parcial | La fórmula es **provisional**: reparte en proporción a la capacidad de cada barco activo. Falta que el cliente confirme la regla real |
| Reporte alimentación vs. mortalidad + exportar CSV | Funcional | |
| Reporte de carnada | Pendiente | El enlace del menú lleva a una acción que no existe (error 404) |
| Alertas por correo (agua fuera de rango) | Funcional con supuestos | Requiere SMTP configurado. Los umbrales (18–26 °C, O₂ ≥ 5 mg/L, pH 7.5–8.5, salinidad 33–37 ppt) son **provisionales**, no confirmados por el cliente. Si el correo falla, el registro se guarda igual y el error solo se escribe en la salida de depuración |
| Alerta por especie tóxica | Parcial | Solo muestra un aviso en pantalla al dar de alta la especie; no envía correo |
| Fitoplancton y cálculo de carga de barco | Pendiente | Las tablas existen en el esquema, pero no hay pantallas |
| Inicio de sesión y roles | Pendiente | No hay autenticación: cualquiera con acceso a la URL puede ver y modificar todo |
| Pruebas automatizadas | Pendiente | No hay proyecto de pruebas; las pruebas son manuales (ver [docs/pruebas](Servax%20bleu%20unificacion/Docs/pruebas.md)) |
| Páginas “About” y “Contact” | Plantilla | Texto por defecto de Visual Studio |

Otros errores conocidos y deudas técnicas están en [Limitaciones conocidas](#limitaciones-conocidas).

---

## Requisitos

| Componente | Versión usada en el proyecto |
|---|---|
| Windows | 10 u 11 (IIS Express viene con Visual Studio) |
| Visual Studio | 2022 versión 17.14 o posterior, o Visual Studio 2026 (la solución usa el formato `.slnx`), con la carga de trabajo “Desarrollo web y ASP.NET” |
| .NET Framework | 4.8.1 (Developer Pack) |
| SQL Server | SQL Server Express o Developer 2019 o posterior, con SQL Server Management Studio (SSMS) |
| Ollama | Versión actual para Windows, con el modelo `qwen2.5-coder:7b` (≈ 4.7 GB de descarga) |
| Hardware | 16 GB de RAM recomendados para correr el modelo local; procesador de varios núcleos. Con GPU las respuestas son más rápidas |
| Navegador | Chrome, Edge o Firefox recientes. Se necesita internet para cargar Bootstrap 5.3, Font Awesome 6.4 y Chart.js desde CDN |

Paquetes NuGet principales (lista completa en `packages.config`): ASP.NET MVC 5.2.9, Razor 3.2.9, ExcelDataReader 3.9.0 y ExcelDataReader.DataSet 3.9.0, System.Text.Json 10.0.11, Newtonsoft.Json 13.0.3, jQuery 3.7.0, jQuery.Validation 1.19.5.

---

## Instalación

```bash
# 1. Clonar el repositorio
git clone https://github.com/KenanRojasArroyo/servax-bleu.git
cd servax-bleu
```

2. Abrir `Servax bleu unificacion.slnx` en Visual Studio.
3. Clic derecho en la solución → **Restaurar paquetes NuGet** (la carpeta `packages/` no se sube al repositorio).
4. Compilar con **Compilar → Compilar solución** (Ctrl + Shift + B). Debe terminar sin errores.

### Instalar el modelo de IA

```bash
# Descargar el modelo (solo la primera vez)
ollama pull qwen2.5-coder:7b

# Comprobar que está disponible
ollama list

# Ollama queda escuchando en http://localhost:11434.
# Si no arrancó como servicio, iniciarlo con:
ollama serve
```

---

## Configuración

El archivo real `Web.config` **no se sube** al repositorio porque contiene la cadena de conexión y la contraseña SMTP (`.gitignore` lo excluye). Se entrega una plantilla:

1. Copiar `Servax bleu unificacion/Web.config.example` a `Servax bleu unificacion/Web.config`.
   *Ojo:* la plantilla solo trae las secciones propias del proyecto. Si Visual Studio ya generó un `Web.config` completo (con `runtime/assemblyBinding` y `system.codedom`), conservar ese archivo y solo reemplazar `connectionStrings` y `appSettings`.
2. Llenar las variables:

| Clave | Dónde | Para qué sirve | Ejemplo |
|---|---|---|---|
| `ConexioBD` | `connectionStrings` | Cadena de conexión a SQL Server. El nombre lleva esa ortografía en el código (`Conexion.cs`); no cambiarlo | `Data Source=localhost\SQLEXPRESS; Initial Catalog=ServaxBleu; Integrated Security=True; TrustServerCertificate=True` |
| `SmtpHost` / `SmtpPort` | `appSettings` | Servidor de correo para alertas | `smtp.gmail.com` / `587` |
| `SmtpUser` | `appSettings` | Cuenta que envía las alertas | `alertas.servax@ejemplo.com` |
| `SmtpPass` | `appSettings` | Contraseña de aplicación de esa cuenta (en Gmail: “contraseñas de aplicación”, requiere verificación en dos pasos) | *(no escribirla en ningún archivo que se suba)* |
| `EmailAlertaDestino` | `appSettings` | Correo que recibe las alertas | `supervisor@ejemplo.com` |
| `OllamaUrl` | `appSettings` | Endpoint de generación de Ollama | `http://localhost:11434/api/generate` |
| `OllamaModel` | `appSettings` | Modelo que se usa para generar SQL | `qwen2.5-coder:7b` |

Si `OllamaUrl` u `OllamaModel` faltan, `TextToSqlService` usa esos mismos valores por defecto.

---

## Base de datos

1. En SSMS, crear la base: `CREATE DATABASE ServaxBleu;` (o el nombre que se puso en `Initial Catalog`).
2. Abrir y ejecutar **`Servax bleu unificacion/Docs/schema.sql`** sobre esa base. Crea 24 tablas, 3 índices y 5 vistas, y carga los catálogos fijos (sitios, presentaciones de alimento, nutrientes, categorías de fitoplancton y estaciones de monitoreo).
3. (Opcional, recomendado) Ejecutar **`Servax bleu unificacion/Docs/datos_prueba.sql`** para cargar datos ficticios: 3 corrales, 3 especies (una marcada como tóxica), 3 barcos, 2 alimentos, lecturas de calidad, muestreos, sensores y registros de alimentación.

El diagrama entidad-relación y el diccionario de datos están en [docs/base-de-datos](Servax%20bleu%20unificacion/Docs/base-de-datos.md). Las versiones anteriores del esquema se conservan en `Docs/Archivo/` y `Docs/historico-diseno/` solo como historial; no hay que ejecutarlas.

---

## Ejecución

1. Verificar que SQL Server y Ollama estén encendidos.
2. En Visual Studio, elegir **IIS Express** y presionar **F5** (o Ctrl + F5 sin depurar).
3. Se abre el navegador en `https://localhost:<puerto>/` con el **Dashboard Operativo** y el menú superior: Dashboard, Monitoreo, Corrales y Biomasa, Alimentación y Barcos.
4. Para comprobar el asistente: ir a **Monitoreo**, escribir “Oxígeno menor a 5” y presionar Enviar. Con los datos de prueba deben aparecer 1 o más lecturas y, en *Detalles técnicos*, la consulta SQL generada.
5. Para comprobar el correo: abrir `/Home/ProbarCorreo`. Debe llegar un mensaje al correo de `EmailAlertaDestino`.

---

## Cuentas de prueba

El sistema **no tiene inicio de sesión ni roles** en esta versión, así que no hay cuentas que entregar. Los roles del manual de usuario (Operaciones de Granja, Control de Calidad, Alimentación y Logística) describen quién usa cada módulo, no permisos distintos.

---

## Pruebas

No hay pruebas automatizadas. Las pruebas son manuales y se registran en [docs/pruebas](Servax%20bleu%20unificacion/Docs/pruebas.md), con casos, pasos y resultado esperado. Para repetirlas se usan los datos de `datos_prueba.sql` y los archivos de ejemplo de `Docs/ejemplos/`:

| Archivo | Se importa en | Resultado esperado |
|---|---|---|
| `monitoreo_calidad_ejemplo.xlsx` | Monitoreo → Importar Excel | “Se registraron exitosamente 3 lecturas…” |
| `inventario_peces_ejemplo.xlsx` | Inventario de Peces → Importar Excel | 1 registro insertado y 1 fila omitida (corral inexistente) |
| `muestreo_agua_ejemplo.xlsx` | `/MuestreoAgua` → Importar Excel | 2 insertados y un correo de resumen por la fila fuera de rango |

---

## Estructura

```
servax-bleu-main/
├── README.md                      Este archivo
├── CHANGELOG.md                   Cambios por versión
├── .gitignore                     Excluye bin/, obj/, packages/ y el Web.config real
├── Servax bleu unificacion.slnx   Solución de Visual Studio
└── Servax bleu unificacion/       Proyecto web ASP.NET MVC 5
    ├── App_Start/                 Rutas, filtros y bundles
    ├── Controllers/               14 controladores (uno por módulo + Home y Reporte)
    ├── Models/                    Clases que representan las tablas (POCO, sin Entity Framework)
    ├── Servicios/                 TextToSqlService (IA) y ServicioNotificaciones (correo)
    ├── Views/                     Vistas Razor por controlador y _Layout compartido
    ├── Content/                   CSS (Bootstrap local, glassmorphism.css, calidad.css)
    ├── Scripts/                   jQuery, Bootstrap y scripts propios
    │   └── interfaces/            Suite de investigación de usuarios (Examen 1); independiente del sistema
    ├── Docs/                      Documentación técnica, esquema SQL, datos de prueba y ejemplos
    │   └── historico-diseno/      Entregables de investigación y diseño (Fases 0–5, ERD v1)
    ├── Conexion.cs                Crea la conexión a SQL Server desde Web.config
    ├── Global.asax(.cs)           Arranque de la aplicación
    └── Web.config.example         Plantilla de configuración sin secretos
```

El acceso a datos es ADO.NET directo (`SqlConnection`, `SqlCommand` con parámetros) dentro de cada controlador; no hay capa de repositorio ni ORM.

---

## Documentación

| Documento | Contenido |
|---|---|
| [Arquitectura](Servax%20bleu%20unificacion/Docs/arquitectura.md) | Componentes, diagrama y recorrido de una consulta al asistente y de un registro con alerta |
| [Base de datos](Servax%20bleu%20unificacion/Docs/base-de-datos.md) | ERD, llaves, índices, vistas y diccionario de datos |
| [Rutas (API)](Servax%20bleu%20unificacion/Docs/api.md) | Rutas de los controladores, parámetros, respuestas y errores |
| [Ficha de IA](Servax%20bleu%20unificacion/Docs/ia.md) | Modelo, prompt, validación, evaluación, respaldo y riesgos del Text-to-SQL |
| [Pruebas](Servax%20bleu%20unificacion/Docs/pruebas.md) | Casos de prueba manuales y su registro |
| [Seguridad y privacidad](Servax%20bleu%20unificacion/Docs/seguridad.md) | Autenticación, datos que se guardan y manejo de claves |
| [Decisiones técnicas](Servax%20bleu%20unificacion/Docs/decisiones.md) | 5 decisiones con alternativas y consecuencias |
| [Histórico de diseño](Servax%20bleu%20unificacion/Docs/historico-diseno/) | Entregables de diseño centrado en el humano (`Fase0`–`Fase5`, `ERD_ServaxBleu.md`, `Documento_Reflexion.md`) |
| Manual de usuario | `Docs/manual-usuario.pdf` |

---

## Limitaciones conocidas

- **Sin autenticación.** No hay login ni roles; `/Home/ProbarCorreo` también es público. No debe exponerse fuera de la red local.
- **Asistente:** la tabla de resultados está atada a las columnas de la tabla `Calidad` (ver ficha de IA). El filtro de seguridad bloquea palabras como `UPDATE` o `DELETE` por coincidencia de texto, por lo que también rechaza una consulta válida que contenga esas palabras dentro de un texto. La protección definitiva debe ser un usuario de SQL Server con permiso solo de lectura (pendiente).
- **Dos fuentes de calidad de agua.** `Calidad` (Monitoreo y asistente), `MuestreoAgua` (dashboard) y `LecturaSensorCorral`/`MuestreoAbiotico` (modelo nuevo) conviven. Lo que se captura en una no aparece en las otras.
- **Umbrales y fórmula provisionales.** Los rangos de alerta y la fórmula de carnada no están confirmados por el cliente; se cambian en `MuestreoAguaController`, `LecturaSensorCorralController`, `MuestreoAbioticoController` y `DistribucionAlimentoController.CalcularDistribucion()`.
- **Registros duplicados.** `LecturaSensorCorral` y `MuestreoAbiotico` tienen restricciones `UNIQUE`; si se repite la combinación, la aplicación muestra la página de error en vez de un mensaje amable.
- **Importación de Excel:** solo lee la primera hoja; las filas con valores no numéricos se omiten sin aviso en Monitoreo. En Inventario, los encabezados deben escribirse sin espacios (`PesoPromedio`, `FechaRegistro`).
- **Gráfica “Alimentación e inventario” del dashboard:** la consulta une `RegistroAlimentacion` con `InventarioPez` por corral, así que si un corral tiene varios registros de inventario, los kilos de alimento y el total de peces salen multiplicados.
- `Microsoft.Data.SqlClient` está referenciado pero el código usa `System.Data.SqlClient`.

---

## Equipo

| Integrante | Módulo o responsabilidad |
|---|---|
| Kenan Rojas Arroyo | Arquitectura, controladores, servicios (Text-to-SQL y alertas) y repositorio |
| Carlos [Apellido] | Diseño de interacción, Task Flows y documentación de pruebas |
| Ximena Resendiz Felix | Base de datos, diccionario de datos y validación de importaciones Excel |
| Mia [Apellido] | Investigación de usuarios, análisis de requerimientos y manual de usuario |
| Fernando [Apellido] | Módulos de operación, reportes CSV y documentación de seguridad |

---

## Créditos y licencias

| Recurso | Uso | Licencia |
|---|---|---|
| ASP.NET MVC 5, Razor, Web Optimization | Framework web | Apache 2.0 |
| Bootstrap 5 | Estilos | MIT |
| jQuery, jQuery Validation | Scripts y validación | MIT |
| Chart.js (CDN) | Gráficas | MIT |
| Font Awesome Free 6.4 (CDN) | Íconos | Íconos CC BY 4.0, código MIT |
| ExcelDataReader 3.9 | Lectura de .xlsx/.xls | MIT |
| Newtonsoft.Json, System.Text.Json | JSON | MIT |
| Ollama | Servidor local del modelo | MIT |
| Qwen2.5-Coder-7B (Alibaba Cloud, equipo Qwen) | Generación de SQL | Apache 2.0 |

Los datos de `datos_prueba.sql` y de `Docs/ejemplos/` son ficticios. Este repositorio no incluye datos reales de la granja ni de las personas entrevistadas.

**Uso de asistentes de IA:** parte de esta documentación se redactó con ayuda de Claude (Anthropic) y Gemini (Google) a partir del código del repositorio; el equipo la revisó contra el sistema.