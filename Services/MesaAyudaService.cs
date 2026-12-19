using System.Data.Common;
using System.Text;
using DurielMesaAyuda.Data;
using DurielMesaAyuda.Models;
using MySqlConnector;

namespace DurielMesaAyuda.Services;

// Lógica de negocio y acceso a datos con ADO.NET (MySqlConnector).
// Las reglas se validan aquí, no solo en la interfaz: la interfaz solo muestra los mensajes.
// Esta parte contiene utilidades, consultas y el mantenimiento de catálogos.
public partial class MesaAyudaService
{
    private readonly DbConnectionFactory _fabrica;

    public MesaAyudaService(DbConnectionFactory fabrica)
    {
        _fabrica = fabrica;
    }

    // ------------------------------------------------------------------
    // Utilidades
    // ------------------------------------------------------------------

    // Fecha y hora del servidor sin fracciones de segundo. Las fechas nunca las escribe el usuario.
    private static DateTime Ahora()
    {
        var n = DateTime.Now;
        return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second);
    }

    private static MySqlCommand Comando(MySqlConnection cn, string sql, MySqlTransaction? tx,
        params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = new MySqlCommand(sql, cn);
        if (tx != null) cmd.Transaction = tx;
        foreach (var p in parametros)
        {
            cmd.Parameters.AddWithValue(p.Nombre, p.Valor ?? DBNull.Value);
        }
        return cmd;
    }

    private static async Task<int> Escalar(MySqlConnection cn, string sql, MySqlTransaction? tx,
        params (string Nombre, object? Valor)[] parametros)
    {
        await using var cmd = Comando(cn, sql, tx, parametros);
        var o = await cmd.ExecuteScalarAsync();
        if (o == null || o is DBNull) return 0;
        return Convert.ToInt32(o);
    }

    private static async Task<int> Ejecutar(MySqlConnection cn, string sql, MySqlTransaction? tx,
        params (string Nombre, object? Valor)[] parametros)
    {
        await using var cmd = Comando(cn, sql, tx, parametros);
        return await cmd.ExecuteNonQueryAsync();
    }

    private static int Ent(DbDataReader r, string col) => Convert.ToInt32(r.GetValue(r.GetOrdinal(col)));

    private static int? EntN(DbDataReader r, string col)
    {
        var o = r.GetOrdinal(col);
        return r.IsDBNull(o) ? (int?)null : Convert.ToInt32(r.GetValue(o));
    }

    private static string Txt(DbDataReader r, string col) => r.GetString(r.GetOrdinal(col));

    private static string? TxtN(DbDataReader r, string col)
    {
        var o = r.GetOrdinal(col);
        return r.IsDBNull(o) ? null : r.GetString(o);
    }

    private static bool Bool(DbDataReader r, string col)
    {
        var o = r.GetOrdinal(col);
        return !r.IsDBNull(o) && Convert.ToInt32(r.GetValue(o)) != 0;
    }

    private static DateTime Fec(DbDataReader r, string col) => r.GetDateTime(r.GetOrdinal(col));

    private static DateTime? FecN(DbDataReader r, string col)
    {
        var o = r.GetOrdinal(col);
        return r.IsDBNull(o) ? (DateTime?)null : r.GetDateTime(o);
    }

    private static string Recortar(string texto, int max) => texto.Length <= max ? texto : texto.Substring(0, max);

    private static ResultadoOperacion ErrorBd(Exception ex) =>
        ResultadoOperacion.Error("No se pudo completar la operación por un error de base de datos: " + ex.Message);

    // ------------------------------------------------------------------
    // Catálogos: categorías, prioridades, estados
    // ------------------------------------------------------------------

    public async Task<List<Categoria>> ListarCategoriasAsync()
    {
        var lista = new List<Categoria>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        const string sql = @"SELECT c.id, c.nombre, COUNT(t.id) AS total
                             FROM categorias c
                             LEFT JOIN tickets t ON t.categoria_id = c.id
                             GROUP BY c.id, c.nombre
                             ORDER BY c.nombre";
        await using var cmd = Comando(cn, sql, null);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Categoria { Id = Ent(r, "id"), Nombre = Txt(r, "nombre"), TotalTickets = Ent(r, "total") });
        }
        return lista;
    }

    public async Task<List<Prioridad>> ListarPrioridadesAsync()
    {
        var lista = new List<Prioridad>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        await using var cmd = Comando(cn, "SELECT id, nombre, orden FROM prioridades ORDER BY orden", null);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Prioridad { Id = Ent(r, "id"), Nombre = Txt(r, "nombre"), Orden = Ent(r, "orden") });
        }
        return lista;
    }

    public async Task<List<Estado>> ListarEstadosAsync()
    {
        var lista = new List<Estado>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        await using var cmd = Comando(cn, "SELECT id, nombre, es_inicial, es_cerrado FROM estados ORDER BY id", null);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Estado
            {
                Id = Ent(r, "id"),
                Nombre = Txt(r, "nombre"),
                EsInicial = Bool(r, "es_inicial"),
                EsCerrado = Bool(r, "es_cerrado")
            });
        }
        return lista;
    }

    public async Task<ResultadoOperacion> CrearCategoriaAsync(string? nombre)
    {
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0) return ResultadoOperacion.Error("El nombre de la categoría es obligatorio.");
        if (nombre.Length > 80) return ResultadoOperacion.Error("El nombre de la categoría no puede superar 80 caracteres.");
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM categorias WHERE nombre = @n", null, ("@n", nombre)) > 0)
                return ResultadoOperacion.Error($"Ya existe una categoría llamada \"{nombre}\".");

            await using var cmd = Comando(cn, "INSERT INTO categorias (nombre) VALUES (@n)", null, ("@n", nombre));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito("Categoría registrada.", (int)cmd.LastInsertedId);
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Renombrar no toca los tickets: ellos solo guardan el id de la categoría.
    public async Task<ResultadoOperacion> RenombrarCategoriaAsync(int id, string? nombre)
    {
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0) return ResultadoOperacion.Error("El nombre de la categoría es obligatorio.");
        if (nombre.Length > 80) return ResultadoOperacion.Error("El nombre de la categoría no puede superar 80 caracteres.");
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM categorias WHERE id = @id", null, ("@id", id)) == 0)
                return ResultadoOperacion.Error("La categoría no existe.");
            if (await Escalar(cn, "SELECT COUNT(*) FROM categorias WHERE nombre = @n AND id <> @id", null,
                    ("@n", nombre), ("@id", id)) > 0)
                return ResultadoOperacion.Error($"Ya existe otra categoría llamada \"{nombre}\".");

            await using var cmd = Comando(cn, "UPDATE categorias SET nombre = @n WHERE id = @id", null,
                ("@n", nombre), ("@id", id));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito("Categoría actualizada. Los tickets que la usan muestran el nuevo nombre.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // ------------------------------------------------------------------
    // Técnicos
    // ------------------------------------------------------------------

    public async Task<List<Tecnico>> ListarTecnicosAsync(bool soloActivos = false)
    {
        var lista = new List<Tecnico>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        const string sql = @"SELECT te.id, te.nombre, te.especialidad, te.activo,
                                    COUNT(t.id) AS asignados,
                                    COALESCE(SUM(CASE WHEN e.es_cerrado = 0 THEN 1 ELSE 0 END), 0) AS pendientes
                             FROM tecnicos te
                             LEFT JOIN tickets t ON t.tecnico_id = te.id
                             LEFT JOIN estados e ON e.id = t.estado_id
                             WHERE (@solo = 0 OR te.activo = 1)
                             GROUP BY te.id, te.nombre, te.especialidad, te.activo
                             ORDER BY te.nombre, te.id";
        await using var cmd = Comando(cn, sql, null, ("@solo", soloActivos ? 1 : 0));
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Tecnico
            {
                Id = Ent(r, "id"),
                Nombre = Txt(r, "nombre"),
                Especialidad = Txt(r, "especialidad"),
                Activo = Bool(r, "activo"),
                TicketsAsignados = Ent(r, "asignados"),
                TicketsPendientes = Ent(r, "pendientes")
            });
        }
        return lista;
    }

    public async Task<ResultadoOperacion> CrearTecnicoAsync(string? nombre, string? especialidad)
    {
        nombre = (nombre ?? "").Trim();
        especialidad = (especialidad ?? "").Trim();
        if (nombre.Length == 0) return ResultadoOperacion.Error("El nombre del técnico es obligatorio.");
        if (especialidad.Length == 0) return ResultadoOperacion.Error("La especialidad del técnico es obligatoria.");
        if (nombre.Length > 100) return ResultadoOperacion.Error("El nombre no puede superar 100 caracteres.");
        if (especialidad.Length > 80) return ResultadoOperacion.Error("La especialidad no puede superar 80 caracteres.");
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            await using var cmd = Comando(cn,
                "INSERT INTO tecnicos (nombre, especialidad, activo) VALUES (@n, @e, 1)", null,
                ("@n", nombre), ("@e", especialidad));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito("Técnico registrado como activo.", (int)cmd.LastInsertedId);
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Cambiar el nombre no toca los tickets: ellos guardan el id del técnico.
    public async Task<ResultadoOperacion> ActualizarTecnicoAsync(int id, string? nombre, string? especialidad)
    {
        nombre = (nombre ?? "").Trim();
        especialidad = (especialidad ?? "").Trim();
        if (nombre.Length == 0) return ResultadoOperacion.Error("El nombre del técnico es obligatorio.");
        if (especialidad.Length == 0) return ResultadoOperacion.Error("La especialidad del técnico es obligatoria.");
        if (nombre.Length > 100) return ResultadoOperacion.Error("El nombre no puede superar 100 caracteres.");
        if (especialidad.Length > 80) return ResultadoOperacion.Error("La especialidad no puede superar 80 caracteres.");
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM tecnicos WHERE id = @id", null, ("@id", id)) == 0)
                return ResultadoOperacion.Error("El técnico no existe.");
            await using var cmd = Comando(cn,
                "UPDATE tecnicos SET nombre = @n, especialidad = @e WHERE id = @id", null,
                ("@n", nombre), ("@e", especialidad), ("@id", id));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito("Técnico actualizado. Sus tickets muestran el nombre nuevo.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // Los técnicos no se eliminan: se desactivan. Un técnico inactivo conserva sus tickets
    // pero no puede recibir asignaciones nuevas.
    public async Task<ResultadoOperacion> CambiarActivoTecnicoAsync(int id, bool activo)
    {
        try
        {
            await using var cn = _fabrica.Crear();
            await cn.OpenAsync();
            if (await Escalar(cn, "SELECT COUNT(*) FROM tecnicos WHERE id = @id", null, ("@id", id)) == 0)
                return ResultadoOperacion.Error("El técnico no existe.");
            await using var cmd = Comando(cn, "UPDATE tecnicos SET activo = @a WHERE id = @id", null,
                ("@a", activo ? 1 : 0), ("@id", id));
            await cmd.ExecuteNonQueryAsync();
            return ResultadoOperacion.Exito(activo
                ? "Técnico activado: puede recibir asignaciones."
                : "Técnico desactivado: conserva sus tickets, pero ya no puede recibir asignaciones nuevas.");
        }
        catch (MySqlException ex)
        {
            return ErrorBd(ex);
        }
    }

    // ------------------------------------------------------------------
    // Consultas de tickets
    // ------------------------------------------------------------------

    private const string SelectTickets = @"SELECT t.id, t.titulo, t.descripcion,
            t.categoria_id, c.nombre AS categoria,
            t.prioridad_id, p.nombre AS prioridad, p.orden AS prioridad_orden,
            t.estado_id, e.nombre AS estado, e.es_cerrado,
            t.tecnico_id, te.nombre AS tecnico, te.activo AS tecnico_activo,
            t.fecha_creacion, t.fecha_cierre
        FROM tickets t
        JOIN categorias c ON c.id = t.categoria_id
        JOIN prioridades p ON p.id = t.prioridad_id
        JOIN estados e ON e.id = t.estado_id
        LEFT JOIN tecnicos te ON te.id = t.tecnico_id ";

    private static T LeerTicket<T>(DbDataReader r) where T : TicketResumen, new()
    {
        return new T
        {
            Id = Ent(r, "id"),
            Titulo = Txt(r, "titulo"),
            CategoriaId = Ent(r, "categoria_id"),
            Categoria = Txt(r, "categoria"),
            PrioridadId = Ent(r, "prioridad_id"),
            Prioridad = Txt(r, "prioridad"),
            PrioridadOrden = Ent(r, "prioridad_orden"),
            EstadoId = Ent(r, "estado_id"),
            Estado = Txt(r, "estado"),
            EsCerrado = Bool(r, "es_cerrado"),
            TecnicoId = EntN(r, "tecnico_id"),
            Tecnico = TxtN(r, "tecnico"),
            TecnicoActivo = Bool(r, "tecnico_activo"),
            FechaCreacion = Fec(r, "fecha_creacion"),
            FechaCierre = FecN(r, "fecha_cierre")
        };
    }

    // Lista tickets según el filtro. Lanza excepción si la base falla; así la interfaz puede
    // distinguir "sin coincidencias" (lista vacía) de "error al consultar".
    public async Task<List<TicketResumen>> ListarTicketsAsync(FiltroTickets? f = null)
    {
        f ??= new FiltroTickets();
        var sql = new StringBuilder(SelectTickets);
        sql.Append("WHERE 1 = 1 ");
        var ps = new List<(string, object?)>();

        if (!string.IsNullOrWhiteSpace(f.Texto))
        {
            sql.Append("AND (t.titulo LIKE @txt OR t.descripcion LIKE @txt) ");
            ps.Add(("@txt", "%" + f.Texto.Trim() + "%"));
        }
        if (f.EstadoId != null)
        {
            sql.Append("AND t.estado_id = @est ");
            ps.Add(("@est", f.EstadoId));
        }
        if (f.CategoriaId != null)
        {
            sql.Append("AND t.categoria_id = @cat ");
            ps.Add(("@cat", f.CategoriaId));
        }
        if (f.PrioridadId != null)
        {
            sql.Append("AND t.prioridad_id = @pri ");
            ps.Add(("@pri", f.PrioridadId));
        }
        if (f.SinAsignar)
        {
            sql.Append("AND t.tecnico_id IS NULL ");
        }
        else if (f.TecnicoId != null)
        {
            sql.Append("AND t.tecnico_id = @tec ");
            ps.Add(("@tec", f.TecnicoId));
        }
        if (f.SoloPendientes)
        {
            sql.Append("AND e.es_cerrado = 0 ");
        }
        if (f.Desde != null)
        {
            sql.Append("AND t.fecha_creacion >= @desde ");
            ps.Add(("@desde", f.Desde.Value.Date));
        }
        if (f.Hasta != null)
        {
            sql.Append("AND t.fecha_creacion < @hasta ");
            ps.Add(("@hasta", f.Hasta.Value.Date.AddDays(1)));
        }
        sql.Append("ORDER BY t.fecha_creacion DESC, t.id DESC");

        var lista = new List<TicketResumen>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        await using var cmd = Comando(cn, sql.ToString(), null, ps.ToArray());
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(LeerTicket<TicketResumen>(r));
        }
        return lista;
    }

    public async Task<TicketDetalle?> ObtenerTicketAsync(int id)
    {
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        await using var cmd = Comando(cn, SelectTickets + "WHERE t.id = @id", null, ("@id", id));
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        var t = LeerTicket<TicketDetalle>(r);
        t.Descripcion = Txt(r, "descripcion");
        return t;
    }

    public async Task<List<CambioEstado>> ListarCambiosAsync(int ticketId)
    {
        var lista = new List<CambioEstado>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        const string sql = @"SELECT cb.id, e_ant.nombre AS anterior, e_nue.nombre AS nuevo, cb.fecha, cb.motivo
                             FROM cambios_estado cb
                             JOIN estados e_ant ON e_ant.id = cb.estado_anterior_id
                             JOIN estados e_nue ON e_nue.id = cb.estado_nuevo_id
                             WHERE cb.ticket_id = @id
                             ORDER BY cb.fecha, cb.id";
        await using var cmd = Comando(cn, sql, null, ("@id", ticketId));
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new CambioEstado
            {
                Id = Ent(r, "id"),
                EstadoAnterior = Txt(r, "anterior"),
                EstadoNuevo = Txt(r, "nuevo"),
                Fecha = Fec(r, "fecha"),
                Motivo = Txt(r, "motivo")
            });
        }
        return lista;
    }

    public async Task<List<Comentario>> ListarComentariosAsync(int ticketId)
    {
        var lista = new List<Comentario>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        await using var cmd = Comando(cn,
            "SELECT id, texto, fecha FROM comentarios WHERE ticket_id = @id ORDER BY fecha, id", null, ("@id", ticketId));
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Comentario { Id = Ent(r, "id"), Texto = Txt(r, "texto"), Fecha = Fec(r, "fecha") });
        }
        return lista;
    }

    public async Task<List<Cierre>> ListarCierresAsync(int ticketId)
    {
        var lista = new List<Cierre>();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        const string sql = @"SELECT ci.id, CONCAT(te.nombre, ' (#', te.id, ')') AS tecnico,
                                    ci.fecha_cierre, ci.explicacion_resolucion
                             FROM cierres ci
                             JOIN tecnicos te ON te.id = ci.tecnico_id
                             WHERE ci.ticket_id = @id
                             ORDER BY ci.fecha_cierre, ci.id";
        await using var cmd = Comando(cn, sql, null, ("@id", ticketId));
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(new Cierre
            {
                Id = Ent(r, "id"),
                Tecnico = Txt(r, "tecnico"),
                FechaCierre = Fec(r, "fecha_cierre"),
                Explicacion = Txt(r, "explicacion_resolucion")
            });
        }
        return lista;
    }

    // Cantidades generales sobre el conjunto completo de tickets, siempre leídas de la base.
    public async Task<ResumenGeneral> ObtenerResumenAsync()
    {
        var res = new ResumenGeneral();
        await using var cn = _fabrica.Crear();
        await cn.OpenAsync();
        const string sql = @"SELECT e.id, e.nombre, e.es_cerrado, COUNT(t.id) AS cantidad
                             FROM estados e
                             LEFT JOIN tickets t ON t.estado_id = e.id
                             GROUP BY e.id, e.nombre, e.es_cerrado
                             ORDER BY e.id";
        await using var cmd = Comando(cn, sql, null);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            var c = new ConteoEstado
            {
                EstadoId = Ent(r, "id"),
                Estado = Txt(r, "nombre"),
                EsCerrado = Bool(r, "es_cerrado"),
                Cantidad = Ent(r, "cantidad")
            };
            res.PorEstado.Add(c);
            res.Total += c.Cantidad;
            if (c.EsCerrado) res.Concluidos += c.Cantidad; else res.Pendientes += c.Cantidad;
        }
        return res;
    }
}
