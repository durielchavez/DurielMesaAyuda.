# Sistema de Mesa de Ayuda — Proyecto Final

**Estudiante:** Duriel Chávez · **Asignatura:** Programación III
**Tecnología:** Blazor Web App (.NET 10, modo interactivo de servidor), MySQL 8 y ADO.NET mediante MySqlConnector.

Aplicación para registrar solicitudes de soporte (tickets), asignarlas a técnicos, darles seguimiento por estados con comentarios, cerrarlas con resolución, reabrirlas y consultar reportes del servicio.

## Requisitos
- .NET 10 SDK
- MySQL Server 8.0 o superior
- MySQL Workbench (o cualquier cliente MySQL)

## Preparar la base de datos
1. Inicie MySQL.
2. Abra `database/mesa_ayuda.sql` en MySQL Workbench y ejecute el script completo.
   Crea la base `mesa_ayuda`, sus tablas y datos ficticios de muestra. **El script elimina y recrea la base `mesa_ayuda`.**

Tablas: `categorias`, `prioridades`, `estados`, `tecnicos`, `tickets`, `cambios_estado`, `comentarios`, `cierres`.
El diagrama está en [`docs/diagrama-base-datos.md`](docs/diagrama-base-datos.md).

## Configurar la conexión
`appsettings.json` solo trae un valor de ejemplo (`CAMBIAR_PASSWORD`). **No escriba ahí su contraseña real.**

Cree el archivo `appsettings.Local.json` junto a `appsettings.json` (está en `.gitignore`, no se sube a GitHub):

```json
{
  "ConnectionStrings": {
    "MySql": "Server=127.0.0.1;Port=3306;Database=mesa_ayuda;User ID=root;Password=SU_CONTRASEÑA;SslMode=None;"
  }
}
```

También puede usar la variable de entorno `ConnectionStrings__MySql`.

## Ejecutar
En la carpeta del `.csproj`:

```
dotnet restore
dotnet build
dotnet run --no-launch-profile --urls=http://localhost:5055
```

Abra `http://localhost:5055`. Si la página de inicio muestra un error de conexión, revise que MySQL esté activo, que haya ejecutado el script y que `appsettings.Local.json` tenga la contraseña correcta.

## Funciones
- **Tickets:** registrar (título, descripción, categoría y prioridad obligatorios), listar, buscar, filtrar por estado, categoría y responsable (con opción "sin asignar"), ver detalle, editar y eliminar con confirmación.
- **Seguimiento de estados:** cada cambio guarda estado anterior, estado nuevo, fecha y hora y un motivo obligatorio. El historial se muestra en orden cronológico.
- **Comentarios:** varios por ticket, con fecha automática, en orden cronológico. Se pueden agregar también a tickets cerrados y no cambian el estado.
- **Cierre y reapertura:** cerrar exige responsable activo y explicación de la resolución; reabrir exige un motivo y conserva los cierres anteriores.
- **Técnicos:** registrar, editar, activar y desactivar. Se distinguen por id aunque tengan el mismo nombre.
- **Categorías:** registrar y renombrar sin afectar a los tickets.
- **Reportes** (con filtro, resumen y exportación a PDF desde el navegador):
  1. *Solicitudes pendientes de resolución* (filtros: categoría y prioridad).
  2. *Carga de trabajo por técnico* (filtros: responsable y período de creación).

## Reglas de estado
- Estados: **Pendiente** (inicial), **En atención** y **Cerrado**.
- Un ticket nuevo comienza en *Pendiente*. Pasa entre *Pendiente* y *En atención* con un motivo obligatorio.
- Seleccionar el estado actual no genera un cambio: la aplicación explica por qué.
- **Cerrar** requiere un responsable activo y una explicación de la resolución. Se registra la fecha de cierre, el cambio de estado y un registro en `cierres`.
- **Reabrir** devuelve el ticket a *Pendiente*, elimina el cierre vigente (los cierres anteriores se conservan) y registra el cambio de estado con su motivo. Si el responsable está inactivo, el ticket queda sin asignar y la aplicación lo informa; la reapertura nunca se rechaza por falta de responsable.
- Un ticket cerrado se puede consultar y comentar, pero para editar sus datos o cambiar el responsable debe reabrirse.
- Un técnico inactivo no recibe asignaciones nuevas, pero conserva los tickets que ya tenía.
- No se elimina un ticket con cambios de estado o comentarios. Un ticket sin ellos se elimina solo tras confirmación.
- Las operaciones de varias tablas usan transacciones: si fallan, no queda el estado actualizado sin su cambio registrado.

## Organización del proyecto
| Carpeta | Contenido |
|---|---|
| `Components` | Páginas y componentes Blazor (`Pages`, `Layout`) |
| `Models` | Clases de datos |
| `Data` | Fábrica de conexiones a MySQL |
| `Services` | Reglas de negocio y acceso a datos con ADO.NET |
| `database` | Script de creación y datos de muestra |
| `docs` | Diagrama, justificación del diseño, evidencia de reportes y guion de defensa |

## Limitaciones conocidas
- No incluye autenticación ni perfiles de usuario.
- La exportación a PDF usa la impresión del navegador ("Guardar como PDF").
- Requiere MySQL activo y la conexión configurada en `appsettings.Local.json`.
- Los datos de muestra son ficticios.

## Mejoras respecto al Hito 2
Se incorporan técnicos, categorías administrables, asignación y reasignación de responsables, historial de cambios de estado con motivo, comentarios de atención, cierre con resolución, reapertura con trazabilidad y dos reportes con filtros y PDF.

> **Pendiente de completar por el estudiante:** agregar aquí, punto por punto, las correcciones hechas a partir de la retroalimentación recibida en el Hito 2.
