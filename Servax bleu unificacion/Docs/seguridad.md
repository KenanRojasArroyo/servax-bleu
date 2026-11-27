# Seguridad y privacidad

## Autenticación y roles

**No implementado.** La aplicación no tiene inicio de sesión, usuarios ni roles: `FilterConfig` solo registra `HandleErrorAttribute` y ningún controlador usa `[Authorize]`. Cualquier persona que llegue a la URL puede consultar, modificar y borrar datos, y abrir `/Home/ProbarCorreo`.

Consecuencia para el despliegue: la aplicación debe correr solo en la red local de la granja, en un equipo controlado. Los requerimientos RF-03 (usuarios y roles), RF-04 (autenticación) y RF-05 (auditoría), registrados en `Scripts/app.json`, quedan como trabajo pendiente. La forma más directa en este framework sería ASP.NET Identity 2 con roles *Operaciones*, *Calidad* y *Administrador*, y `[Authorize(Roles = "...")]` en los controladores.

## Protecciones que sí existen

| Riesgo | Protección | Dónde |
|---|---|---|
| Inyección SQL en formularios | Todas las consultas de los módulos usan parámetros (`@Nombre`, `AddWithValue`) | Controladores |
| Falsificación de solicitudes (CSRF) | `[ValidateAntiForgeryToken]` en los POST de alta, edición y baja | Controladores, excepto `Home/CargarExcel`, `Home/ConsultarAsistente`, `InventarioPez/CargarExcel` y `MuestreoAgua/CargarExcel` |
| XSS en el asistente | La vista escapa la pregunta, el SQL y los errores con `escaparHtml` antes de insertarlos | `Views/Home/Monitoreo.cshtml` |
| XSS en vistas Razor | Razor codifica por defecto la salida `@...` | Vistas |
| IA que modifica datos | Prompt de solo lectura + `ValidarSoloLectura` (lista de palabras prohibidas) | `TextToSqlService` |
| Borrado en cascada accidental | Las FK no tienen `ON DELETE CASCADE`; borrar un catálogo usado falla con aviso | `schema.sql`, controladores |

**Riesgo abierto del asistente:** el SQL generado se ejecuta con el mismo usuario de base de datos que el resto de la aplicación (con permisos de escritura). El filtro de palabras reduce el riesgo, pero no lo elimina. Recomendación: una segunda cadena de conexión con un usuario que solo tenga `db_datareader` para `ConsultarAsistente`.

## Datos que guarda el sistema

| Dato | Tipo | ¿Es personal? |
|---|---|---|
| Corrales, especies, peces, crecimiento, alimentación, barcos | Operativo | No |
| Lecturas de calidad del agua y nutrientes | Operativo | No |
| `RegistroAlimentacion.Responsable` | Nombre de quien registró | **Sí** (nombre de un trabajador) |
| Campos `Observaciones` | Texto libre | Puede contener nombres si alguien los escribe |
| Correo de destino de alertas | Configuración (`Web.config`) | Sí (correo laboral) |

**Tiempo de conservación:** no hay borrado automático; los registros se guardan hasta que alguien los elimina desde la aplicación o la base de datos. La política de conservación la debe definir la granja.

**Preguntas al asistente:** no se guardan en la base de datos. El historial de las últimas 4 consultas vive solo en la página abierta y se pierde al recargar. Ni las preguntas ni los datos salen del equipo, porque el modelo es local.

**Datos que salen del equipo:** los correos de alerta (nombre de corral o sitio, fecha y valores medidos) pasan por el servidor SMTP configurado. El navegador descarga estilos y scripts de CDN públicos (jsdelivr, cdnjs), lo que revela a esos servicios la IP de quien abre la página.

## Manejo de claves

- La cadena de conexión y la contraseña SMTP viven solo en `Web.config`, que `.gitignore` excluye. En el repositorio se sube `Web.config.example` con valores de ejemplo.
- Para Gmail se usa una **contraseña de aplicación**, no la contraseña de la cuenta.
- Si una clave real llegó a un commit, hay que **revocarla** (generar otra contraseña de aplicación): borrarla en un commit nuevo no la quita del historial de Git.
- Se recomienda `Integrated Security=True` (autenticación de Windows) para no escribir contraseña de SQL Server.
- Revisión de esta versión: no se encontraron contraseñas ni tokens en los archivos del repositorio. Se reemplazó por un valor de ejemplo un correo personal que estaba en `Web.config.example`.

## Datos de entrevistas

Los documentos históricos de diseño en `docs/historico-diseno/` (`Fase0…`, `Documento_Reflexion.md`) fueron anonimizados reemplazando el nombre personal de la entrevistada por su puesto (“Supervisora de Operaciones”). Los datos de prueba son ficticios.