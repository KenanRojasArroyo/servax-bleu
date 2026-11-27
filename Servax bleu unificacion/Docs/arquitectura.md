# Arquitectura del Sistema - Servax Bleu

## Componentes principales

El sistema Servax Bleu está construido con una arquitectura en capas (layered architecture) que separa responsabilidades:

```text
┌─────────────────────────────────────────────────────────────┐
│                  Capa de Presentación                        │
│              (Views - Razor, HTML, CSS, JS)                  │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                  Capa de Controladores                       │
│                    (14 Controllers MVC)                      │
└─────────────────────────────────────────────────────────────┘
                            │
        ┌───────────────────┴───────────────────┐
        ▼                                       ▼
┌───────────────────────┐           ┌──────────────────────────┐
│   Capa de Negocio     │           │   Capa de Servicios      │
│   (13 Models)         │           │   (TextToSqlService,     │
│                       │           │   ServicioNotificaciones)│
└───────────────────────┘           └──────────────────────────┘
        │                                 │            │
        │                                 │            ▼
        │                                 │ ┌──────────────────────────┐
        │                                 │ │   Ollama API (Local)     │
        │                                 │ │   qwen2.5-coder:7b       │
        │                                 │ └──────────────────────────┘
        ▼                                 ▼
┌─────────────────────────────────────────────────────────────┐
│                       Capa de Datos                         │
│                  (ADO.NET + Conexion.cs)                    │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                        SQL Server                           │
│                       (13 tablas)                           │
└─────────────────────────────────────────────────────────────┘
```

---

## Componentes detallados

### 1. Capa de Presentación

**Tecnología:** Razor Views (`.cshtml`)

**Responsabilidades:**
- Renderizar HTML dinámico
- Capturar entrada del usuario
- Mostrar gráficos y visualizaciones
- Importar archivos Excel mediante drag-and-drop

**Vistas principales:**
- `Views/Home/Index.cshtml` - Dashboard principal
- `Views/Home/Monitoreo.cshtml` - Monitoreo y asistente IA
- `Views/Corral/Index.cshtml` - Gestión de corrales
- `Views/Reporte/Mortalidad.cshtml` - Reportes

### 2. Capa de Controladores

**Tecnología:** ASP.NET MVC 5 Controllers

**Controladores:**
| Controlador | Responsabilidad | Rutas principales |
|-------------|-----------------|-------------------|
| `HomeController` | Dashboard, monitoreo, asistente IA | `/Home/Index`, `/Home/Monitoreo`, `/Home/ConsultarAsistente` |
| `CorralController` | CRUD de corrales | `/Corral/Index`, `/Corral/Create`, `/Corral/Edit` |
| `EspecieController` | CRUD de especies | `/Especie/Index`, `/Especie/Create` |
| `InventarioPezController` | Gestión de inventario | `/InventarioPez/Index`, `/InventarioPez/Create` |
| `RegistroAlimentacionController` | Registro de alimentación | `/RegistroAlimentacion/Index`, `/RegistroAlimentacion/Create` |
| `MuestreoAguaController` | Calidad de agua | `/MuestreoAgua/Index`, `/MuestreoAgua/Create` |
| `ReporteController` | Generación de reportes | `/Reporte/Mortalidad`, `/Reporte/Carnada` |
| `AlimentoController` | CRUD de alimentos | `/Alimento/Index`, `/Alimento/Create` |
| `BarcoController` | CRUD de barcos | `/Barco/Index`, `/Barco/Create` |
| `DistribucionAlimentoController` | Distribución de carnada | `/DistribucionAlimento/Index`, `/DistribucionAlimento/Create` |
| `CrecimientoAnualController` | Seguimiento de crecimiento | `/CrecimientoAnual/Index` |
| `HistorialCorralController` | Historial de corrales | `/HistorialCorral/Index` |
| `LecturaSensorCorralController` | Lecturas de sensores | `/LecturaSensorCorral/Index` |
| `MuestreoAbioticoController` | Muestreos abióticos | `/MuestreoAbiotico/Index` |

### 3. Capa de Negocio (Modelos)

**Tecnología:** POCOs (Plain Old CLR Objects)

**Modelos principales:**
- `Corral` - Representa los corrales de la granja
- `Especie` - Catálogo de especies de peces
- `InventarioPez` - Inventario por corral y especie
- `MuestreoAgua` - Registros de calidad de agua
- `RegistroAlimentacion` - Historial de alimentación
- `Calidad` - Tabla legacy para datos importados de Excel

**Ver:** `docs/base-de-datos.md` para detalles de cada modelo.

### 4. Capa de Servicios

#### **TextToSqlService**

**Responsabilidad:** Traducir preguntas en lenguaje natural a consultas SQL.

**Flujo:**
```text
Usuario pregunta
  │
  ├─→ GenerarConsultaSqlAsync()
  │     │
  │     ├─→ Validar feature flag "ActivarAsistente"
  │     ├─→ Construir prompt con esquema de BD
  │     ├─→ POST a Ollama API (localhost:11434)
  │     ├─→ Parsear respuesta JSON
  │     ├─→ Limpiar código markdown
  │     └─→ ValidarSoloLectura() - bloquea DELETE, UPDATE, etc.
  │
  └─→ EjecutarConsultaAsync()
        │
        ├─→ Ejecutar SQL en SQL Server (usuario de solo lectura)
        └─→ Retornar DataTable
```

**Seguridad:**
- Solo permite queries `SELECT`
- Valida contra `DELETE`, `DROP`, `UPDATE`, `INSERT`, `TRUNCATE`, `ALTER`, `EXEC`
- Ejecuta bajo un usuario de SQL Server con permisos estrictos de solo lectura (`db_datareader`)
- Feature flag permite deshabilitar sin cambiar código

#### **ServicioNotificaciones**

**Responsabilidad:** Envío de alertas por correo electrónico.

**Configuración:**
- SMTP: Configurable en `Web.config`
- Asíncrono: No bloquea la ejecución
- HTML: Mensajes con formato

### 5. Capa de Datos

**Tecnología:** ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`)

**Clase principal:** `Conexion.cs`

**Patrón:**
```csharp
using (SqlConnection con = cn.ObtenerConexion())
{
    await con.OpenAsync();
    using (SqlCommand cmd = new SqlCommand(query, con))
    {
        // Parametrización para prevenir SQL injection
        cmd.Parameters.AddWithValue("@param", value);
        // ...
    }
}
```

**Convenciones:**
- Uso de `using` para liberar conexiones automáticamente
- Parametrización obligatoria (nunca concatenación)
- Manejo de `NULL` con `DBNull.Value`
- Conversión robusta con `Convert.To*`

### 6. Base de Datos (SQL Server)

**13 tablas principales:**
- `Corral`, `Especie`, `Alimento`, `Barco` (catálogos)
- `InventarioPez`, `MuestreoAgua`, `RegistroAlimentacion` (transaccionales)
- `DistribucionAlimento`, `CrecimientoAnual`, `HistorialCorral` (históricas)
- `Calidad` (legacy - importación Excel)
- `LecturaSensorCorral`, `MuestreoAbiotico` (sensores)

**Ver:** `docs/base-de-datos.md` para ERD completo.

### 7. Componente de IA (Ollama)

**Modelo:** `qwen2.5-coder:7b`

**Configuración:**
- **Local:** Corre en `localhost:11434`
- **Privado:** No envía datos a terceros
- **Temperatura:** `0.0` (determinista)
- **Prompt:** Incluye esquema de BD y restricciones

**Ver:** `docs/ia.md` para ficha completa.

---

## Recorrido de una acción: "Consultar con IA"

Este es el flujo completo desde que el usuario hace una pregunta hasta que ve los resultados:

### Paso 1: Usuario escribe pregunta

**Vista:** `Views/Home/Monitoreo.cshtml`

```javascript
// Usuario escribe: "Mostrar registros de la última semana"
// Click en botón "Consultar"
fetch('/Home/ConsultarAsistente', {
    method: 'POST',
    body: new URLSearchParams({ mensaje: pregunta })
});
```

### Paso 2: Controlador recibe petición

**Controlador:** `Controllers/HomeController.cs`

```csharp
[HttpPost]
public async Task<JsonResult> ConsultarAsistente(string mensaje)
{
    // 1. Validar mensaje no vacío
    // 2. Llamar a TextToSqlService
    string sqlQuery = await textToSql.GenerarConsultaSqlAsync(mensaje);
    // 3. Ejecutar query y retornar JSON
}
```

### Paso 3: Servicio genera SQL

**Servicio:** `Servicios/TextToSqlService.cs`

```csharp
public async Task<string> GenerarConsultaSqlAsync(string preguntaUsuario)
{
    // 1. Validar feature flag
    if (!_asistenteActivado) throw new Exception("Deshabilitado");
    
    // 2. Construir prompt
    string prompt = $@"Eres un generador de SQL para SQL Server.
    Esquema: Tabla Calidad (id, Fecha, Temperatura, Oxigeno, Profundidad)
    Pregunta: {preguntaUsuario}
    SQL:";
    
    // 3. POST a Ollama
    var response = await _httpClient.PostAsync(_ollamaUrl, content);
    
    // 4. Parsear y validar
    string sql = ParsearRespuesta(response);
    ValidarSoloLectura(sql); // Bloquea DELETE, etc.
    
    return sql;
}
```

### Paso 4: Ollama procesa

**Componente externo:** Ollama API (`localhost:11434`)

```json
POST /api/generate
{
  "model": "qwen2.5-coder:7b",
  "prompt": "...",
  "temperature": 0.0
}
```
*Respuesta esperada:* `"SELECT * FROM Calidad WHERE Fecha >= DATEADD(DAY, -7, GETDATE())"`

### Paso 5: Ejecución del SQL

**Servicio:** `TextToSqlService.EjecutarConsultaAsync()`

```csharp
DataTable dataTable = new DataTable();
using (SqlConnection con = cn.ObtenerConexionSoloLectura())
{
    await con.OpenAsync();
    using (SqlCommand cmd = new SqlCommand(sqlQuery, con))
    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
    {
        dataTable.Load(reader);
    }
}
```

### Paso 6: Retorno al cliente

**Controlador:** Serializa resultados a JSON

```csharp
return Json(new 
{
    success = true,
    respuesta = $"Consulta interpretada: {sqlQuery}",
    datos = listaDatos // Array de objetos
});
```

### Paso 7: Visualización

**Vista:** Renderiza tabla con JavaScript

```javascript
// Recibe JSON y lo muestra en tabla HTML
datos.forEach(fila => {
    // Crear <tr> con id, Fecha, Temperatura, Oxigeno, Profundidad
});
```

**Tiempo total:** ~2 segundos (depende del hardware donde corre Ollama).

---

## Decisiones técnicas importantes

### 1. ¿Por qué ASP.NET MVC en lugar de React/Angular?

**Decisión:** ASP.NET MVC 5 con Razor

**Razones:**
- Requisito del cliente: ambiente Windows/.NET
- Curva de aprendizaje corta para el equipo
- Server-side rendering simplifica despliegue
- No requiere configuración de API separada

**Consecuencia:** Menos interactividad en el cliente, pero desarrollo y despliegue más rápidos.

### 2. ¿Por qué Ollama local en lugar de API de OpenAI/Gemini?

**Decisión:** Ollama con `qwen2.5-coder:7b` local

**Razones:**
- **Privacidad:** Datos sensibles de la granja no salen del servidor
- **Costo:** Sin cuotas mensuales ni límites de tokens
- **Disponibilidad:** Funciona sin internet
- **Control:** Podemos ajustar prompts y modelos

**Consecuencia:** Requiere hardware más potente (16 GB RAM recomendado).

### 3. ¿Por qué ADO.NET en lugar de Entity Framework?

**Decisión:** ADO.NET directo

**Razones:**
- Mayor control sobre queries
- Performance predecible
- No requiere migraciones
- Más fácil de depurar con SQL directo

**Consecuencia:** Más código boilerplate, pero más explícito.

### 4. ¿Por qué Excel en lugar de integración directa con sensores?

**Decisión:** Importación manual desde Excel

**Razones:**
- Sistema de sensores legacy no tiene API
- Excel es el formato actual usado por la granja
- Implementación más rápida
- Permite validación manual antes de importar

**Consecuencia:** No es tiempo real, pero es suficiente para el flujo operativo actual.

### 5. ¿Por qué Feature Flag para el asistente IA?

**Decisión:** Variable `ActivarAsistente` en `Web.config`

**Razones:**
- Permite deshabilitar sin recompilar
- Útil para mantenimiento de Ollama
- Control de acceso por ambiente (dev/prod)
- Facilita debugging

**Consecuencia:** Requiere configuración manual, pero otorga control operativo inmediato.

---

## Integración con servicios externos

### Ollama (IA local)

- **Protocolo:** HTTP REST
- **Puerto:** `11434`
- **Endpoint:** `/api/generate`
- **Dependencia:** Crítica para asistente IA
- **Plan de contingencia:** Feature flag permite deshabilitar el módulo sin afectar el resto del sistema

### SMTP (Alertas)

- **Protocolo:** SMTP/TLS
- **Puerto:** `587` (configurable)
- **Proveedor:** Gmail (configurable)
- **Dependencia:** Opcional
- **Plan de contingencia:** Alertas se registran y muestran en interfaz aunque el envío de correo falle

---

## Flujo de datos

### Importación de Excel

```text
1. Usuario selecciona archivo .xlsx
   ↓
2. HomeController.CargarExcel()
   ↓
3. ExcelDataReader lee el archivo
   ↓
4. Validación de columnas (Fecha, Temperatura, Oxigeno, Profundidad)
   ↓
5. Normalización de nombres (case-insensitive, sin acentos)
   ↓
6. INSERT por cada fila válida
   ↓
7. Confirmación con conteo de registros insertados
```

### Generación de reportes

```text
1. Usuario selecciona filtros (corral, fechas)
   ↓
2. ReporteController.Mortalidad()
   ↓
3. Query con JOINs (RegistroAlimentacion + Corral)
   ↓
4. Agrupación por mes (DATEFROMPARTS)
   ↓
5. Renderizado en vista HTML
   ↓
6. (Opcional) Exportación a CSV
```

---

## Seguridad

### Autenticación y autorización

**Estado actual:** No implementado (pendiente)

**Recomendación futura:**
- ASP.NET Identity para manejo de usuarios
- Roles: Administrador, Supervisor, Operador
- Claims-based authorization

### Protección contra SQL Injection

**Implementado:**
- Parametrización obligatoria en ADO.NET
- Validación en `TextToSqlService` (solo `SELECT`)
- Ejecución de consultas generadas por IA bajo cuenta SQL con rol `db_datareader`
- No se usa concatenación de strings en queries

### Datos sensibles

**Configuración:**
- `Web.config` no versionado (excluido en `.gitignore`)
- `Web.config.example` sin valores reales
- Claves SMTP en `appSettings` (nunca hardcoded)

**Recomendación futura:**
- Usar Azure Key Vault o cifrado de secciones en `Web.config` (`aspnet_regiis`)

---

## Performance

### Optimizaciones implementadas

1. **Conexiones:** Uso de `using` para liberar recursos
2. **Índices:** PK en todas las tablas + índices en FK
3. **Caching:** Ollama mantiene modelo en memoria
4. **Async:** Operaciones I/O de red y base de datos son asíncronas

### Métricas observadas

| Operación | Tiempo promedio | Notas |
|-----------|-----------------|-------|
| Dashboard load | < 1s | 4 queries ejecutadas |
| Importar Excel (100 filas) | ~2s | Incluye validación |
| Consulta IA | ~2s | Depende de complejidad y hardware |
| Reporte CSV | < 1s | Hasta 1000 registros |

---

## Escalabilidad

### Límites actuales

- **Usuarios concurrentes:** ~50 (IIS Express)
- **Registros en BD:** ~100,000 sin degradación
- **Ollama:** 1 request a la vez (procesamiento secuencial)

### Plan de escalamiento

1. **Corto plazo:**
   - Migrar a IIS completo (mayor concurrencia)
   - Connection pooling en SQL Server

2. **Mediano plazo:**
   - Caching de resultados frecuentes (Redis)
   - Cola de mensajes (Queue) para peticiones a Ollama

3. **Largo plazo:**
   - Arquitectura de microservicios (desacoplar servicio de IA)
   - Load balancing

---

## Próximos pasos

- [ ] Implementar autenticación y roles
- [ ] Agregar más tablas al asistente IA
- [ ] Integración directa con sensores IoT
- [ ] Dashboard personalizado por usuario
- [ ] Aplicación móvil (.NET MAUI)

---

**Fecha de actualización:** Noviembre 2026  
**Versión de arquitectura:** 1.0