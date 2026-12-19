namespace DurielMesaAyuda.Components;

// Funciones pequeñas de presentación compartidas por las páginas.
public static class Ui
{
    public static string Fecha(DateTime f) => f.ToString("dd/MM/yyyy");

    public static string FechaHora(DateTime f) => f.ToString("dd/MM/yyyy HH:mm");

    public static string FechaHora(DateTime? f) => f.HasValue ? f.Value.ToString("dd/MM/yyyy HH:mm") : "—";

    public static string ClaseEstado(bool cerrado, string estado)
    {
        if (cerrado) return "cerrado";
        return estado == "En atención" ? "atencion" : "pendiente";
    }

    public static int? ParseNullable(string? texto) => int.TryParse(texto, out var v) ? v : (int?)null;

    public static int ParseInt(string? texto) => int.TryParse(texto, out var v) ? v : 0;
}
