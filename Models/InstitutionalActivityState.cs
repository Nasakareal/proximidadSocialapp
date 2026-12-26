namespace ProximidadSocialApp.Models;

internal static class InstitutionalActivityState
{
    public static string Normalize(string? value) => value?.Trim().ToLowerInvariant() ?? "";

    public static bool IsCompleted(string? value) => Normalize(value) == "realizada";
    public static bool IsPending(string? value) => Normalize(value) is "programada" or "pospuesta";

    public static void RequireCompleted(string endpoint, string? value, long? id = null)
    {
        if (IsCompleted(value)) return;
        var state = Normalize(value) switch
        {
            "programada" => "programada",
            "cancelada" => "cancelada",
            "pospuesta" => "pospuesta",
            "" => "no informado",
            _ => "desconocido"
        };
        var reference = id is > 0 ? $" (folio {id:D6})" : "";
        throw new InvalidOperationException($"La API {endpoint} devolvió un estado {state}{reference}. Este módulo solo debe recibir actividades realizadas. Verifica la versión del backend.");
    }
}
