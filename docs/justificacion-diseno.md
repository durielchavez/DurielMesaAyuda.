# Justificación del diseño de la base de datos

El diseño corresponde a la estructura que realmente usa la aplicación (ver `database/mesa_ayuda.sql` y `Services/`).

## Decisiones principales

| Regla del enunciado | Cómo la permite el diseño |
|---|---|
| Cambiar el nombre de una categoría no debe tocar los tickets. | `tickets` guarda solo `categoria_id`. El nombre vive únicamente en `categorias`; al renombrarla, todas las consultas con `JOIN` muestran el nombre nuevo. |
| Los técnicos se distinguen aunque tengan el mismo nombre. | `tecnicos.id` es la llave; `nombre` no es único. La interfaz muestra `Nombre (#id)`. |
| Un técnico se retira de nuevas asignaciones sin perder sus tickets. | Se desactiva (`activo = 0`) y nunca se elimina. Los tickets conservan `tecnico_id`. La aplicación rechaza nuevas asignaciones a inactivos. |
| Un ticket puede estar sin responsable. | `tickets.tecnico_id` admite `NULL`. Quitar o cambiar el responsable es un `UPDATE` de esa columna, sin recrear el ticket. |
| Historial de estados que no se sobrescribe. | Tabla `cambios_estado` (solo se insertan filas) con estado anterior, estado nuevo, fecha y motivo no vacío (`CHECK`). El estado actual está en `tickets.estado_id` y se actualiza en la misma transacción que inserta el cambio. |
| Estados definidos por el equipo, no fijos en el código. | Tabla `estados` con `es_inicial` y `es_cerrado`. Las reglas de la aplicación consultan esas banderas en lugar de nombres escritos en el código. |
| Comentarios que se conservan y no se editan. | Tabla `comentarios`; la aplicación solo inserta y consulta. |
| Cierres sucesivos sin sobrescribir. | `tickets.fecha_cierre` guarda solo el cierre **vigente** (`NULL` si no hay). Cada cierre queda en `cierres` con fecha, técnico y explicación. Al reabrir se pone `fecha_cierre = NULL` y los registros de `cierres` se mantienen. |
| No eliminar tickets con seguimiento. | Las llaves foráneas de `cambios_estado`, `comentarios` y `cierres` **no** tienen `ON DELETE CASCADE`: la base impide borrar un ticket con historial, y la aplicación lo explica antes. |
| Fechas coherentes. | `CHECK (fecha_cierre IS NULL OR fecha_cierre >= fecha_creacion)`. Las fechas las asigna la aplicación; el usuario no las escribe. |
| Títulos, descripciones y motivos vacíos o solo con espacios. | `CHECK (CHAR_LENGTH(TRIM(...)) > 0)` en la base, además de la validación en `MesaAyudaService`. |

## Integridad en dos capas
Las reglas de negocio se validan en `Services/MesaAyudaService*.cs` (así protegen la aplicación aunque cambie la interfaz). La base de datos agrega restricciones (`NOT NULL`, `UNIQUE`, `CHECK`, llaves foráneas) como segunda defensa.

## Transacciones
Las operaciones que tocan varias tablas (`CambiarEstadoAsync`, `CerrarTicketAsync`, `ReabrirTicketAsync`) usan `BeginTransaction`/`CommitAsync`. Si algo falla, se revierte todo: el ticket no queda con un estado nuevo sin su registro en `cambios_estado`. La lectura inicial usa `SELECT ... FOR UPDATE` para evitar que dos operaciones simultáneas lean el mismo estado.

## Seguridad en el acceso a datos
Todas las consultas usan parámetros (`@nombre`) mediante `MySqlCommand.Parameters`; no se concatenan datos del usuario dentro del SQL. Los únicos fragmentos de SQL armados dinámicamente (filtros de listado) son texto fijo escrito en el código, y los valores siempre viajan como parámetros.
