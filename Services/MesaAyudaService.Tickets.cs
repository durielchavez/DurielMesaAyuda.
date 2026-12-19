using DurielMesaAyuda.Models;
using MySqlConnector;

namespace DurielMesaAyuda.Services;

// Operaciones que modifican tickets. Las que tocan varias tablas usan una transacción:
// si algo falla, no queda el estado actualizado sin su cambio registrado.
public partial class MesaAyudaService
{
    private sealed class EstadoTicket
    {
        public int EstadoId { get; set; }
        public bool EsCerrado { get; set; }
        public int? TecnicoId { get; set; }
        public bool TecnicoActivo { get; set; }
    }

    // Lee (y bloquea dentro de la transacción) el estado actual del ticket.
    private static async Task<EstadoTicket?> LeerEstadoTicket(MySqlConnection cn, MySqlTransaction? tx, int ticketId)
    {
        const string sql = @"SELECT t.estado_id, e.es_cerrado, t.tecnico_id, te.activo AS tecnico_activo
                             FROM tickets t
                             JOIN estados e ON e.id = t.estado_id
                             LEFT JOIN tecnicos te ON te.id = t.tecnico_id
                             WHERE t.id = @id FOR UPDATE";
        await using var cmd = Comando(cn, sql, tx, ("@id", ticketId));
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new EstadoTicket
        {
            EstadoId = Ent(r, "estado_id"),
            EsCerrado = Bool(r, "es_cerrado"),
            TecnicoId = EntN(r, "tecnico_id"),
            TecnicoActivo = Bool(r, "tecnico_activo")
        };
    }

    private static Task<int> IdEstadoInicial(MySqlConnection cn, MySqlTransaction? tx) =>
        Escalar(cn, "SELECT id FROM estados WHERE es_inicial = 1 ORDER BY id LIMIT 1", tx);

    private static Task<int> IdEstadoCerrado(MySqlConnection cn, MySqlTransaction? tx) =>
        Escalar(cn, "SELECT id FROM estados WHERE es_cerrado = 1 ORDER BY id LIMIT 1", tx);

    private static Task<int> InsertarCambio(MySqlConnection cn, MySqlTransaction tx, int ticketId,
        int anteriorId, int nuevoId, DateTime fecha, string motivo) =>
        Ejecutar(cn,
            @"INSERT INTO cambios_estado (ticket_id, estado_anterior_id, estado_nuevo_id, fecha, motivo)
              VALUES (@t, @a, @n, @f, @m)", tx,
            ("@t", ticketId), ("@a", anteriorId), ("@n", nuevoId), ("@f", fecha), ("@m", Recortar(motivo, 500)));

    // ------------------------------------------------------------------
    // Crear y editar
    // ------------------------------------------------------------------

    public async Task<ResultadoOperacion> CrearTicketAsync(string? titulo, string? descripcion,
        int categoriaId, int prioridadId, int? tecnicoId)
    {
        titulo = (titulo ?? "").Trim();
        descripcion = (descripcion ?? "").Trim();
        if (titulo.Length == 0) return ResultadoOperacion.Error("El título es obligatorio y no puede quedar vacío ni solo con espacios.");
        if (titulo.Length > 150) return ResultadoOperacion.Error("El título no puede superar 150 caracteres.");
        if (descripcion.Length == 0) return ResultadoOperacion.Error("La descripción es obligatoria y no puede quedar vacía ni solo con espacios.");
        if (categoriaId <= 0) return ResultadoOperacion.Error("Seleccione una categoría.");
        if (prioridadId <= 0) return ResultadoOperacion.Error("Seleccione una prioridad.");

        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM categorias WHERE id = @id", null, ("@id", categoriaId)) == 0)
                return ResultadoOperacion.Error("La categoría seleccionada no existe.");
            if (await Escalar(cn, "SELECT COUNT(*) FROM prioridades WHERE id = @id", null, ("@id", prioridadId)) == 0)
                return ResultadoOperacion.Error("La prioridad seleccionada no existe.");
            if (tecnicoId != null)
            {
                if (await Escalar(cn, "SELECT COUNT(*) FROM tecnicos WHERE id = @id AND activo = 1", null, ("@id", tecnicoId)) == 0)
                    return ResultadoOperacion.Error("El técnico seleccionado no existe o está inactivo y no puede recibir asignaciones.");
            }
            int inicial = await IdEstadoInicial(cn, null);
            if (inicial == 0) return ResultadoOperacion.Error("El catálogo de estados no define un estado inicial.");

            await using var cmd = Comando(cn,
                @"INSERT INTO tickets (titulo, descripcion, categoria_id, prioridad_id, estado_id, tecnico_id, fecha_creacion)
                  VALUES (@ti, @de, @ca, @pr, @es, @te, @fe)", null,
                ("@ti", titulo), ("@de", descripcion), ("@ca", categoriaId), ("@pr", prioridadId),
                ("@es", inicial), ("@te", tecnicoId), ("@fe", Ahora()));
            await cmd.ExecuteNonQueryAsync();
            int id = (int)cmd.LastInsertedId;
            return ResultadoOperacion.Exito($"Ticket #{id} registrado en el estado inicial.", id);
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    public async Task<ResultadoOperacion> EditarTicketAsync(int ticketId, string? titulo, string? descripcion,
        int categoriaId, int prioridadId)
    {
        titulo = (titulo ?? "").Trim();
        descripcion = (descripcion ?? "").Trim();
        if (titulo.Length == 0) return ResultadoOperacion.Error("El título es obligatorio y no puede quedar vacío ni solo con espacios.");
        if (titulo.Length > 150) return ResultadoOperacion.Error("El título no puede superar 150 caracteres.");
        if (descripcion.Length == 0) return ResultadoOperacion.Error("La descripción es obligatoria y no puede quedar vacía ni solo con espacios.");
        if (categoriaId <= 0) return ResultadoOperacion.Error("Seleccione una categoría.");
        if (prioridadId <= 0) return ResultadoOperacion.Error("Seleccione una prioridad.");

        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe.");
            if (st.EsCerrado)
                return ResultadoOperacion.Error("Un ticket cerrado no se puede editar. Reábralo primero.");
            if (await Escalar(cn, "SELECT COUNT(*) FROM categorias WHERE id = @id", tx, ("@id", categoriaId)) == 0)
                return ResultadoOperacion.Error("La categoría seleccionada no existe.");
            if (await Escalar(cn, "SELECT COUNT(*) FROM prioridades WHERE id = @id", tx, ("@id", prioridadId)) == 0)
                return ResultadoOperacion.Error("La prioridad seleccionada no existe.");

            await using (var cmd = Comando(cn,
                @"UPDATE tickets SET titulo = @ti, descripcion = @de, categoria_id = @ca, prioridad_id = @pr
                  WHERE id = @id", tx,
                ("@ti", titulo), ("@de", descripcion), ("@ca", categoriaId), ("@pr", prioridadId), ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            return ResultadoOperacion.Exito("Ticket actualizado.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // ------------------------------------------------------------------
    // Asignación de responsable
    // ------------------------------------------------------------------

    // tecnicoId = null retira al responsable (el ticket queda sin asignar).
    public async Task<ResultadoOperacion> AsignarTecnicoAsync(int ticketId, int? tecnicoId)
    {
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe.");
            if (st.EsCerrado)
                return ResultadoOperacion.Error("Un ticket cerrado no puede cambiar de responsable. Reábralo primero.");
            if (st.TecnicoId == tecnicoId)
                return ResultadoOperacion.Error(tecnicoId == null
                    ? "El ticket ya estaba sin asignar; no se realizó ningún cambio."
                    : "Ese técnico ya es el responsable del ticket; no se realizó ningún cambio.");
            if (tecnicoId != null)
            {
                if (await Escalar(cn, "SELECT COUNT(*) FROM tecnicos WHERE id = @id", tx, ("@id", tecnicoId)) == 0)
                    return ResultadoOperacion.Error("El técnico seleccionado no existe.");
                if (await Escalar(cn, "SELECT COUNT(*) FROM tecnicos WHERE id = @id AND activo = 1", tx, ("@id", tecnicoId)) == 0)
                    return ResultadoOperacion.Error("El técnico está inactivo y no puede recibir asignaciones nuevas.");
            }

            await using (var cmd = Comando(cn, "UPDATE tickets SET tecnico_id = @te WHERE id = @id", tx,
                ("@te", tecnicoId), ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            return ResultadoOperacion.Exito(tecnicoId == null
                ? "Responsable retirado: el ticket quedó sin asignar."
                : "Responsable asignado.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // ------------------------------------------------------------------
    // Seguimiento de estados
    // ------------------------------------------------------------------

    // Cambio entre estados NO cerrados (por ejemplo Pendiente -> En atención).
    // Cerrar y reabrir tienen su propio flujo porque exigen datos adicionales.
    public async Task<ResultadoOperacion> CambiarEstadoAsync(int ticketId, int estadoNuevoId, string? motivo)
    {
        motivo = (motivo ?? "").Trim();
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe.");
            if (estadoNuevoId <= 0) return ResultadoOperacion.Error("Seleccione el nuevo estado.");
            if (st.EstadoId == estadoNuevoId)
                return ResultadoOperacion.Error("El ticket ya está en ese estado, por eso no se registró ningún cambio.");
            if (st.EsCerrado)
                return ResultadoOperacion.Error("Un ticket cerrado solo puede reabrirse. Use la opción \"Reabrir ticket\".");

            if (await Escalar(cn, "SELECT COUNT(*) FROM estados WHERE id = @id", tx, ("@id", estadoNuevoId)) == 0)
                return ResultadoOperacion.Error("El estado seleccionado no existe.");
            if (await Escalar(cn, "SELECT COUNT(*) FROM estados WHERE id = @id AND es_cerrado = 1", tx, ("@id", estadoNuevoId)) > 0)
                return ResultadoOperacion.Error("Para cerrar el ticket use la opción \"Cerrar con resolución\".");
            if (motivo.Length == 0)
                return ResultadoOperacion.Error("El motivo del cambio de estado es obligatorio.");

            await using (var cmd = Comando(cn, "UPDATE tickets SET estado_id = @n WHERE id = @id", tx,
                ("@n", estadoNuevoId), ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await InsertarCambio(cn, tx, ticketId, st.EstadoId, estadoNuevoId, Ahora(), motivo);
            await tx.CommitAsync();
            return ResultadoOperacion.Exito("Estado actualizado y cambio registrado en el historial.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Cierra el ticket: exige responsable activo y explicación de la resolución.
    // Registra el cambio de estado, la fecha de cierre vigente y un cierre en el historial de cierres.
    public async Task<ResultadoOperacion> CerrarTicketAsync(int ticketId, string? explicacion)
    {
        explicacion = (explicacion ?? "").Trim();
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe.");
            if (st.EsCerrado) return ResultadoOperacion.Error("El ticket ya está cerrado.");
            if (st.TecnicoId == null || !st.TecnicoActivo)
                return ResultadoOperacion.Error(st.TecnicoId == null
                    ? "Para cerrar el ticket debe tener un responsable activo. Asigne un técnico activo antes de cerrar."
                    : "El responsable actual está inactivo. Asigne un técnico activo antes de cerrar el ticket.");
            if (explicacion.Length == 0)
                return ResultadoOperacion.Error("La explicación de la resolución es obligatoria para cerrar el ticket.");

            int cerrado = await IdEstadoCerrado(cn, tx);
            if (cerrado == 0) return ResultadoOperacion.Error("El catálogo de estados no define un estado cerrado.");
            var ahora = Ahora();

            await using (var cmd = Comando(cn,
                "UPDATE tickets SET estado_id = @c, fecha_cierre = @f WHERE id = @id", tx,
                ("@c", cerrado), ("@f", ahora), ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await InsertarCambio(cn, tx, ticketId, st.EstadoId, cerrado, ahora, "Cierre con resolución: " + explicacion);
            await using (var cmd = Comando(cn,
                @"INSERT INTO cierres (ticket_id, tecnico_id, fecha_cierre, explicacion_resolucion)
                  VALUES (@t, @te, @f, @e)", tx,
                ("@t", ticketId), ("@te", st.TecnicoId), ("@f", ahora), ("@e", explicacion)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            return ResultadoOperacion.Exito("Ticket cerrado. Se registró la resolución y la fecha de cierre.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Reabre un ticket cerrado en el estado inicial (Pendiente) con un motivo obligatorio.
    // El cierre anterior se conserva en el historial; el ticket deja de tener un cierre vigente.
    // Si el responsable sigue activo se conserva; si está inactivo, el ticket queda sin asignar.
    public async Task<ResultadoOperacion> ReabrirTicketAsync(int ticketId, string? motivo)
    {
        motivo = (motivo ?? "").Trim();
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe.");
            if (!st.EsCerrado) return ResultadoOperacion.Error("Solo se puede reabrir un ticket cerrado.");
            if (motivo.Length == 0) return ResultadoOperacion.Error("El motivo de la reapertura es obligatorio.");

            int inicial = await IdEstadoInicial(cn, tx);
            if (inicial == 0) return ResultadoOperacion.Error("El catálogo de estados no define un estado inicial.");

            int? tecnico = st.TecnicoId;
            bool liberado = false;
            if (tecnico != null && !st.TecnicoActivo)
            {
                tecnico = null;
                liberado = true;
            }

            await using (var cmd = Comando(cn,
                "UPDATE tickets SET estado_id = @e, fecha_cierre = NULL, tecnico_id = @te WHERE id = @id", tx,
                ("@e", inicial), ("@te", tecnico), ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await InsertarCambio(cn, tx, ticketId, st.EstadoId, inicial, Ahora(), "Reapertura: " + motivo);
            await tx.CommitAsync();

            string msg = "Ticket reabierto en el estado inicial. El cierre anterior se conserva en el historial.";
            if (liberado)
                msg += " El responsable anterior está inactivo, por lo que el ticket quedó sin asignar.";
            return ResultadoOperacion.Exito(msg);
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // ------------------------------------------------------------------
    // Comentarios y eliminación
    // ------------------------------------------------------------------

    // Se puede comentar en tickets pendientes y cerrados. Comentar no cambia el estado.
    public async Task<ResultadoOperacion> AgregarComentarioAsync(int ticketId, string? texto)
    {
        texto = (texto ?? "").Trim();
        if (texto.Length == 0)
            return ResultadoOperacion.Error("El comentario no puede estar vacío ni contener solo espacios.");
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM tickets WHERE id = @id", null, ("@id", ticketId)) == 0)
                return ResultadoOperacion.Error("El ticket no existe.");
            await using var cmd = Comando(cn,
                "INSERT INTO comentarios (ticket_id, texto, fecha) VALUES (@t, @x, @f)", null,
                ("@t", ticketId), ("@x", texto), ("@f", Ahora()));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito("Comentario agregado.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Solo se puede eliminar un ticket sin cambios de estado ni comentarios.
    public async Task<ResultadoOperacion> EliminarTicketAsync(int ticketId)
    {
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            using var tx = cn.BeginTransaction();
            var st = await LeerEstadoTicket(cn, tx, ticketId);
            if (st == null) return ResultadoOperacion.Error("El ticket no existe o ya fue eliminado.");

            int cambios = await Escalar(cn, "SELECT COUNT(*) FROM cambios_estado WHERE ticket_id = @id", tx, ("@id", ticketId));
            int comentarios = await Escalar(cn, "SELECT COUNT(*) FROM comentarios WHERE ticket_id = @id", tx, ("@id", ticketId));
            if (cambios > 0 || comentarios > 0)
                return ResultadoOperacion.Error(
                    $"No se puede eliminar: el ticket tiene {cambios} cambio(s) de estado y {comentarios} comentario(s) registrados. Se conserva para mantener su seguimiento.");

            await using (var cmd = Comando(cn, "DELETE FROM tickets WHERE id = @id", tx, ("@id", ticketId)))
            {
                await cmd.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            return ResultadoOperacion.Exito($"Ticket #{ticketId} eliminado.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }
}
