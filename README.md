# Sistema de Mesa de Ayuda — Proyecto Final
**Estudiante:** Duriel Chávez · **Asignatura:** Programación III  
**Tecnología:** Blazor Web App, .NET 10, MySQL y ADO.NET mediante MySqlConnector.

## Requisitos
.NET 10 SDK, MySQL Server 8.0 o superior y MySQL Workbench o cliente MySQL.

## Preparar base de datos
1. Inicie MySQL.
2. Abra `database/mesa_ayuda.sql` en MySQL Workbench.
3. Ejecute el script completo. Crea `mesa_ayuda`, tablas de categorías, técnicos, tickets, historial y comentarios, además de datos ficticios.

## Conexión
Edite `appsettings.json` y sustituya `CAMBIAR_PASSWORD` por la contraseña local de MySQL. No suba contraseñas reales al repositorio.

## Ejecutar
En la carpeta del `.csproj`: `dotnet restore`, `dotnet build`, `dotnet run --no-launch-profile --urls=http://localhost:5055`. Abra `http://localhost:5055`.

## Funciones
Tickets (crear, consultar, editar, filtrar, eliminar con confirmación); categorías (registrar y actualizar); técnicos (registrar, editar, activar/desactivar); asignación y reasignación; historial de cambios de estado con motivo; cierre con técnico activo y resolución; reapertura; comentarios; Reporte 1 de estado general; Reporte 2 de carga de trabajo por técnico. Los reportes se pueden imprimir y guardar como PDF desde el navegador.

## Reglas de estado
Los tickets nuevos comienzan Pendiente. Estados: Pendiente, En atención y Cerrado. Los cambios requieren motivo. Cerrar exige responsable activo. Reabrir vuelve a Pendiente, elimina el cierre vigente y conserva los eventos previos. Un ticket cerrado se consulta y admite comentarios, pero debe reabrirse para editar datos o cambiar responsable. No se elimina un ticket con historial o comentarios.

## Organización
`Components`: páginas Blazor; `Models`: entidades; `Data`: conexión; `Services`: lógica y acceso ADO.NET; `database`: script SQL; `docs`: diagrama, justificación y guion de defensa.

## Limitaciones conocidas
No incluye autenticación ni perfiles. La exportación PDF utiliza la impresión del navegador. Requiere MySQL activo y conexión configurada. Los registros de demostración son ficticios.

## Mejoras respecto al Hito 2
Se incorporan técnicos, categorías administrables, asignaciones, historial, comentarios, cierre con resolución, reapertura, conservación de trazabilidad y dos reportes filtrables.
