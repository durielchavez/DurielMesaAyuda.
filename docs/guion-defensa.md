# Guion de defensa individual

Prepare antes de empezar: MySQL activo, script ejecutado, aplicación corriendo en `http://localhost:5055` y el código abierto en Visual Studio. Cada flujo dura 5 minutos de demostración y 5 de preguntas.

## Flujo A — Atención y seguimiento
**Recorrido:** registrar un comentario, cambiar su estado, cerrarlo con resolución y reabrirlo.

1. **Tickets → Registrar ticket:** cree uno con título, descripción, categoría y prioridad (puede intentar dejarlo vacío para mostrar el mensaje de validación).
2. En el detalle, **asigne** un técnico activo.
3. Agregue un **comentario** y muestre que queda con fecha automática y que el estado no cambia.
4. **Cambie el estado** a *En atención* con un motivo. Intente elegir el mismo estado para mostrar el mensaje explicativo.
5. **Cierre con resolución** (muestre que sin responsable activo no deja cerrar). Observe la fecha de cierre vigente y el nuevo registro en *Cierres registrados*.
6. Agregue otro comentario al ticket cerrado (está permitido) y pruebe editar el título (no se permite: debe reabrir).
7. **Reabra** con un motivo. Muestre que el cierre anterior se conserva y que el historial muestra los cambios en orden cronológico.

**Relaciones que debe explicar:** un ticket tiene muchos comentarios (`comentarios.ticket_id`), muchos cambios de estado (`cambios_estado.ticket_id`) y muchos cierres (`cierres.ticket_id`). Reabrir no crea otra solicitud: pone `fecha_cierre = NULL`, cambia `estado_id` y agrega una fila en `cambios_estado`; los cierres anteriores permanecen en `cierres`.

**Operación para seguir de punta a punta — cerrar un ticket:**
1. Clic en *Cerrar ticket* → `Cerrar()` en `Components/Pages/TicketVista.razor`.
2. `Ejecutar(...)` llama a `Servicio.CerrarTicketAsync` en `Services/MesaAyudaService.Tickets.cs`.
3. El servicio abre una transacción, lee el estado con `LeerEstadoTicket` (`SELECT ... FOR UPDATE`), valida responsable activo y explicación, hace `UPDATE tickets`, inserta en `cambios_estado` y en `cierres`, y confirma (`CommitAsync`).
4. Devuelve un `ResultadoOperacion`; la página muestra el mensaje y recarga con `CargarAsync()` el ticket, los comentarios, el historial y los cierres.

## Flujo B — Coordinación y reportes
**Recorrido:** mantener información de un técnico, asignar o reasignar un ticket, consultar solicitudes pertinentes y generar un reporte filtrado con su PDF.

1. **Técnicos:** edite el nombre o la especialidad de un técnico y **desactive** a uno (`Carlos Mendoza #4` ya está inactivo y tiene tickets). Muestre que sigue apareciendo en sus tickets y que no aparece en la lista para asignar.
2. Con **Ver tickets** de un técnico, muestre el listado filtrado por responsable (y un técnico sin tickets para mostrar la ausencia de coincidencias).
3. Abra el ticket #10 (responsable inactivo) y **reasígnelo** a un técnico activo.
4. **Reportes → Carga de trabajo por técnico:** filtre por período, compare el resumen con el detalle y con los datos conocidos (ver `docs/reportes.md`).
5. Pulse **Imprimir / Guardar como PDF** y muestre el archivo.

**Relaciones que debe explicar:** `tickets.tecnico_id` (puede ser `NULL`) apunta a `tecnicos.id`; renombrar un técnico no toca los tickets porque guardan el id; el reporte agrupa los tickets por responsable y cuenta pendientes con `estados.es_cerrado = 0`.

**Operación para seguir de punta a punta — generar el reporte 2:**
1. Clic en *Generar reporte* → `Generar()` en `Components/Pages/ReporteTecnicos.razor`.
2. Arma un `FiltroTickets` y llama a `Servicio.ListarTicketsAsync`.
3. `ListarTicketsAsync` (`Services/MesaAyudaService.cs`) construye el `WHERE` con parámetros, ejecuta la consulta con `JOIN` y devuelve los `TicketResumen`.
4. La página agrupa por responsable (`GroupBy`) para calcular asignadas, pendientes y cerradas, y muestra el resumen y el detalle.

## Preguntas probables (alcance individual)
- **¿Por qué `tickets.fecha_cierre` y una tabla `cierres`?** La primera guarda solo el cierre vigente; la segunda conserva todos los cierres para no sobrescribirlos.
- **¿Qué pasa si falla el `INSERT` del historial?** La transacción se revierte; el ticket no queda con el estado nuevo.
- **¿Cómo evita inyección SQL?** Con parámetros (`MySqlCommand.Parameters`) en todas las consultas.
- **¿Dónde se validan las reglas?** En `MesaAyudaService`, no solo en la interfaz; la base agrega `CHECK`, `UNIQUE` y llaves foráneas.
- **¿Por qué un técnico no se elimina?** Para no perder los tickets y cierres que tiene asociados; se desactiva.
- **¿Cómo se distingue "sin coincidencias" de "error"?** `ListarTicketsAsync` lanza excepción si la base falla; la página la captura y muestra el error. Una lista vacía muestra el aviso de sin coincidencias.
- **¿Por qué una contraseña en `appsettings.Local.json`?** Para no subirla a GitHub; el archivo está en `.gitignore`.
