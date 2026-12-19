# Evidencia y explicación de los reportes

Ambos reportes se generan desde los datos guardados en MySQL, aplican al menos un filtro, indican el criterio aplicado, incluyen un resumen con totales, distinguen "sin coincidencias" de "error de base de datos" y se pueden guardar como PDF con el botón **Imprimir / Guardar como PDF** (el navegador repite el encabezado de las tablas en cada página y evita cortar filas).

## Reporte 1 — Solicitudes pendientes de resolución
- **Ruta:** `/reportes/pendientes`
- **Pregunta que responde:** ¿qué solicitudes siguen sin resolverse y cómo se distribuyen por estado y prioridad?
- **Quién lo usa y qué decide:** el responsable de la mesa de ayuda; decide qué solicitudes atender primero.
- **Filtros:** categoría y prioridad.
- **Columnas del detalle:** número, título, categoría, prioridad, estado, responsable, fecha de creación y días abiertos.
- **Orden:** prioridad de mayor a menor y, dentro de cada una, la más antigua primero.
- **Cálculos:** conteo de solicitudes por estado, conteo por prioridad y total. *Días abiertos* = parte entera de (momento de generación − fecha de creación).
- **Código:** `Components/Pages/ReportePendientes.razor` y `ListarTicketsAsync` (con `SoloPendientes = true`) en `Services/MesaAyudaService.cs`.

### Comprobación con los datos de muestra
| Criterio | Resultado esperado |
|---|---|
| Sin filtros | 8 solicitudes pendientes: Pendiente 3 (#4, #7, #12) y En atención 5 (#3, #5, #8, #10, #11). Por prioridad: Crítica 1, Alta 1, Media 3, Baja 3. |
| Categoría = Redes | 2 solicitudes (#8 y #12). |
| Categoría = Hardware | 2 solicitudes (#3 y #10). |
| Prioridad = Crítica | 1 solicitud (#11). |
| Categoría = Impresoras y prioridad = Alta | Sin coincidencias (el reporte muestra el aviso, no un error). |

## Reporte 2 — Carga de trabajo por técnico
- **Ruta:** `/reportes/tecnicos`
- **Pregunta que responde:** ¿cómo se reparten las solicitudes entre los técnicos en un período y cuántas siguen pendientes?
- **Quién lo usa y qué decide:** el responsable de la mesa de ayuda; decide reasignaciones y el balance de carga.
- **Filtros:** responsable (todos, solo sin asignar o un técnico) y rango de fechas de creación (desde / hasta).
- **Resumen:** por responsable, solicitudes asignadas, pendientes y cerradas; fila de totales. Las solicitudes sin responsable aparecen como "Sin asignar".
- **Detalle:** número, título, responsable, estado, fecha de creación y cierre vigente.
- **Código:** `Components/Pages/ReporteTecnicos.razor` y `ListarTicketsAsync` en `Services/MesaAyudaService.cs`.

### Comprobación con los datos de muestra
| Criterio | Resultado esperado |
|---|---|
| Sin filtros | Carlos Mendoza #1: 2 asignadas (1 pendiente, 1 cerrada). Ana Rodríguez #2: 4 (2 pendientes, 2 cerradas). Luis Pérez #3: 2 (2 pendientes). Carlos Mendoza #4 (inactivo): 2 (1 pendiente, 1 cerrada). Sin asignar: 2 (2 pendientes). **Total 12; pendientes 8; cerradas 4.** |
| Creadas del 10/12/2026 al 18/12/2026 | 7 solicitudes, todas pendientes: Carlos Mendoza #1 → 1 (#8); Ana Rodríguez #2 → 2 (#7, #11); Luis Pérez #3 → 2 (#3, #5); Sin asignar → 2 (#4, #12). |
| Solo sin asignar | 2 solicitudes (#4 y #12). |
| Desde 20/12/2026 | Sin coincidencias. |
| Desde > Hasta | Mensaje de error de validación; no consulta la base. |


## Cómo verificar los PDF
1. Abra el reporte, aplique el filtro y pulse **Imprimir / Guardar como PDF**.
2. En el destino del navegador elija **Guardar como PDF**.
3. Compare los totales del PDF con la tabla de "Comprobación" de este documento y con una consulta directa en MySQL, por ejemplo:

```sql
SELECT e.nombre, COUNT(*) FROM tickets t JOIN estados e ON e.id = t.estado_id
WHERE e.es_cerrado = 0 GROUP BY e.nombre;
```
