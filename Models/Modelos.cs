namespace DurielMesaAyuda.Models;

public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public int TotalTickets { get; set; }
}

public class Prioridad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public int Orden { get; set; }
}

public class Estado
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool EsInicial { get; set; }
    public bool EsCerrado { get; set; }
}

public class Tecnico
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Especialidad { get; set; } = "";
    public bool Activo { get; set; }
    public int TicketsAsignados { get; set; }
    public int TicketsPendientes { get; set; }

    // El id se muestra para distinguir a técnicos con el mismo nombre.
    public string Etiqueta => $"{Nombre} (#{Id}, {Especialidad})" + (Activo ? "" : " - inactivo");
}

public class TicketResumen
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public int PrioridadId { get; set; }
    public string Prioridad { get; set; } = "";
    public int PrioridadOrden { get; set; }
    public int EstadoId { get; set; }
    public string Estado { get; set; } = "";
    public bool EsCerrado { get; set; }
    public int? TecnicoId { get; set; }
    public string? Tecnico { get; set; }
    public bool TecnicoActivo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaCierre { get; set; }

    public string ResponsableTexto =>
        TecnicoId == null ? "Sin asignar" : $"{Tecnico} (#{TecnicoId})" + (TecnicoActivo ? "" : " - inactivo");
}

public class TicketDetalle : TicketResumen
{
    public string Descripcion { get; set; } = "";
}

public class CambioEstado
{
    public int Id { get; set; }
    public string EstadoAnterior { get; set; } = "";
    public string EstadoNuevo { get; set; } = "";
    public DateTime Fecha { get; set; }
    public string Motivo { get; set; } = "";
}

public class Comentario
{
    public int Id { get; set; }
    public string Texto { get; set; } = "";
    public DateTime Fecha { get; set; }
}

public class Cierre
{
    public int Id { get; set; }
    public string Tecnico { get; set; } = "";
    public DateTime FechaCierre { get; set; }
    public string Explicacion { get; set; } = "";
}

public class FiltroTickets
{
    public string? Texto { get; set; }
    public int? EstadoId { get; set; }
    public int? CategoriaId { get; set; }
    public int? PrioridadId { get; set; }
    public int? TecnicoId { get; set; }
    public bool SinAsignar { get; set; }
    public bool SoloPendientes { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class ConteoEstado
{
    public int EstadoId { get; set; }
    public string Estado { get; set; } = "";
    public bool EsCerrado { get; set; }
    public int Cantidad { get; set; }
}

public class ResumenGeneral
{
    public int Total { get; set; }
    public int Pendientes { get; set; }
    public int Concluidos { get; set; }
    public List<ConteoEstado> PorEstado { get; set; } = new();
}

public class ResultadoOperacion
{
    public bool Ok { get; set; }
    public string Mensaje { get; set; } = "";
    public int Id { get; set; }

    public static ResultadoOperacion Exito(string mensaje, int id = 0) =>
        new ResultadoOperacion { Ok = true, Mensaje = mensaje, Id = id };

    public static ResultadoOperacion Error(string mensaje) =>
        new ResultadoOperacion { Ok = false, Mensaje = mensaje };
}
