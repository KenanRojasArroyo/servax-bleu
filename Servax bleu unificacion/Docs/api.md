# Rutas del sistema

Servax Bleu no expone una API REST separada: es una aplicación MVC cuyas rutas devuelven páginas HTML, y solo tres devuelven JSON o archivos. Todas siguen la ruta convencional `/{controlador}/{acción}/{id}` (`App_Start/RouteConfig.cs`).

**Permiso:** no hay autenticación, así que todas las rutas son públicas para quien llegue al servidor (ver [seguridad](seguridad.md)).

**Convenciones comunes**

- Los formularios `POST` de alta, edición y baja exigen el token antifalsificación (`[ValidateAntiForgeryToken]`); sin él responden **500** con `HttpAntiForgeryException`. Las rutas `CargarExcel` y `ConsultarAsistente` **no** lo validan.
- Si un `id` no existe, `Edit`, `Delete` y `Details` responden **404** (`HttpNotFound`).
- Tras guardar, se redirige (**302**) al listado con un mensaje en `TempData["Exito"]` o `TempData["Error"]`.
- Si la validación falla, se responde **200** con el mismo formulario y los errores bajo cada campo.
- Un error de SQL Server no controlado (por ejemplo, violar una restricción `UNIQUE`) responde **500** con la página de error.

## Rutas JSON y de archivo

### `POST /Home/ConsultarAsistente`

Propósito: traducir una pregunta en lenguaje natural a SQL con el modelo local y devolver los resultados.

```
Entrada (form-urlencoded):  mensaje=Oxígeno menor a 5
Éxito 200:
{
  "success": true,
  "respuesta": "Consulta interpretada: `SELECT * FROM Calidad WHERE Oxigeno < 5`",
  "datos": [
    { "id": 5, "Fecha": "05/11/2026", "Temperatura": 21.1, "Oxigeno": 4.8, "Profundidad": 3 }
  ]
}
Error 200 (success = false):
  { "success": false, "respuesta": "Por favor escribe una consulta válida." }          ← mensaje vacío
  { "success": false, "respuesta": "No se pudo conectar con Ollama. Verifica ..." }      ← Ollama apagado
  { "success": false, "respuesta": "Por seguridad solo se permiten consultas de lectura (SELECT)." }
  { "success": false, "respuesta": "<mensaje de SQL Server>" }                           ← SQL inválido
```

Los errores se devuelven con código 200 y `success = false`; la vista decide qué mostrar. Cada elemento de `datos` siempre tiene las cinco claves; si la consulta no trae esa columna, el valor es `0` (o `"-"` en `Fecha`). El SQL de ejemplo es ilustrativo: el texto exacto depende del modelo.

### `GET /LecturaSensorCorral/ObtenerSensores?idCorral={id}`

Llena la lista de sensores del formulario de lectura al cambiar de corral.

```
Éxito 200: [ { "Value": "1", "Text": "AquaHub S-001 (3.00 m)", ... }, ... ]   ← lista de SelectListItem
```

### `GET /Reporte/MortalidadCsv?idCorral=&desde=&hasta=`

Descarga `reporte_mortalidad.csv` (UTF-8) con columnas `Corral,Mes,TotalAlimentoKg,TotalMortalidad`. Todos los parámetros son opcionales y usan el mismo filtro que la pantalla.

## Inicio, monitoreo y reportes

| Método | Ruta | Parámetros | Respuesta |
|---|---|---|---|
| GET | `/` o `/Home/Index` | — | Dashboard con 4 gráficas |
| GET | `/Home/Monitoreo` | `fechaInicio`, `fechaFin` (opcionales, `yyyy-MM-dd`) | Tabla y gráfica de `Calidad` en ese rango |
| POST | `/Home/CargarExcel` | `archivoExcel` (multipart, .xlsx/.xls) | 302 a Monitoreo con “Se registraron exitosamente N lecturas…” o error |
| POST | `/Home/ConsultarAsistente` | `mensaje` | JSON (ver arriba) |
| GET | `/Home/ProbarCorreo` | — | Envía un correo de prueba y muestra “¡Proceso terminado!” (aunque el envío falle) |
| GET | `/Home/About`, `/Home/Contact` | — | Páginas de plantilla |
| GET | `/Reporte/Mortalidad` | `idCorral`, `desde`, `hasta` (opcionales) | Tabla corral × mes: alimento (kg), mortalidad y kg por muerte |
| GET | `/Reporte/MortalidadCsv` | mismos | Archivo CSV |
| GET | `/Reporte/Carnada` | — | **404: la acción no existe**, aunque aparece en el menú |

## Catálogos y registros (patrón CRUD)

Cada módulo de la tabla tiene estas rutas, salvo donde se indica:

| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/{Módulo}` | Listado (con filtro si aplica) |
| GET | `/{Módulo}/Create` | Formulario vacío |
| POST | `/{Módulo}/Create` | Valida e inserta |
| GET | `/{Módulo}/Edit/{id}` | Formulario con datos |
| POST | `/{Módulo}/Edit/{id}` | Valida y actualiza |
| GET | `/{Módulo}/Delete/{id}` | Pantalla de confirmación |
| POST | `/{Módulo}/Delete/{id}` | Borra (`DeleteConfirmed`) |

| Módulo | Filtro en listado | Diferencias | Validación en el servidor |
|---|---|---|---|
| `Corral` | — | Tiene `Details/{id}` | Nombre obligatorio; baja bloqueada si hay registros relacionados |
| `Especie` | — | Tiene `Details/{id}` | Nombre obligatorio; aviso “marcada como TÓXICA” al crear |
| `Barco` | — | | Nombre obligatorio y capacidad > 0; baja bloqueada si tiene distribuciones |
| `Alimento` | — | | Nombre; baja bloqueada si tiene alimentación o distribuciones |
| `InventarioPez` | `idCorral` | `POST /InventarioPez/CargarExcel` | Corral y especie obligatorios |
| `RegistroAlimentacion` | `idCorral` | | Corral, alimento y cantidad > 0 |
| `CrecimientoAnual` | `idCorral` | | Corral y especie; calcula `TasaCrecimiento` si viene vacía |
| `HistorialCorral` | `idCorral` | **Sin** `Edit` | Corral obligatorio |
| `LecturaSensorCorral` | `idCorral` | `GET ObtenerSensores` | Corral; sensor si el método es *Sensor*; alerta por correo |
| `MuestreoAbiotico` | `idSitio` | Inserta cabecera + nutrientes en transacción | Sitio obligatorio; alerta si O₂ < 5 |
| `MuestreoAgua` | `idCorral` | `POST /MuestreoAgua/CargarExcel`; no está en el menú | Corral obligatorio; alerta por umbrales |
| `DistribucionAlimento` | — | `GET/POST Distribuir` en lugar de `Create`; **sin** `Edit` | Cantidad > 0 y al menos un barco activo |

### `POST /DistribucionAlimento/Distribuir`

```
Entrada:  idCorral=1, idAlimento=1, cantidadTotalToneladas=50, fecha=2026-11-20
Efecto:   con Barco Prueba 1 (30 t) y Barco Prueba 2 (20 t) activos inserta
          2 filas en DistribucionAlimento: 30.00 t y 20.00 t
Éxito:    302 a /DistribucionAlimento con "Distribución generada: 50 ton repartidas entre 2 barco(s)."
Errores:  200 con formulario y "La cantidad total a distribuir debe ser mayor a cero."
          200 con formulario y "No hay barcos activos registrados. Da de alta al menos uno en el módulo de Barcos."
```

### Importaciones de Excel

Las tres leen solo la **primera hoja** y usan la primera fila como encabezado. Las columnas se reconocen si el encabezado, en minúsculas y sin acentos, **contiene** la palabra clave.

| Ruta | Columnas (palabra clave) | Reglas |
|---|---|---|
| `/Home/CargarExcel` → tabla `Calidad` | `temp`, `oxi`/`o2`, `prof` obligatorias; `fech`/`date`/`dia` opcional | Sin fecha se usa la de hoy. Filas con valores no numéricos se omiten sin aviso |
| `/InventarioPez/CargarExcel` | `corral`, `especie`, `cantidad`, `pesopromedio`, `estado`, `fecharegistro`, `observaciones` | Corral y especie deben existir con el mismo nombre; si no, la fila se omite y se cuenta |
| `/MuestreoAgua/CargarExcel` | `corral`, `fecha`, `temperatura`, `oxigeno`, `profundidad`, `ph`, `salinidad`, `nutrientes`, `irregularidad`, `observaciones` | Igual que Inventario; envía un solo correo resumen con las filas fuera de rango |

Ejemplos listos en `docs/ejemplos/`.