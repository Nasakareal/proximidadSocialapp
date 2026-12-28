using System.Globalization;
using ProximidadSocialApp.Models;

namespace ProximidadSocialApp.Views;

internal static class ActivityShare
{
    internal static Task ShareAsync(ActivityRow activity)
    {
        var date = "FECHA Y HORA NO REGISTRADAS.";
        if (DateTimeOffset.TryParse(activity.ActivityAt, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var captured))
        {
            var local = TimeZoneInfo.ConvertTime(captured, TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City"));
            date = local.ToString("dd 'DE' MMMM 'DE' yyyy', SIENDO LAS' HH:mm 'HORAS.'",
                CultureInfo.GetCultureInfo("es-MX")).ToUpperInvariant();
        }

        var lines = new List<string>
        {
            "*SUBSECRETARÍA DE OPERACIÓN POLICIAL.*",
            "*COORDINACIÓN DE AGRUPAMIENTOS.*",
            "*AGRUPAMIENTO DE PROXIMIDAD SOCIAL Y VIOLENCIA DE GÉNERO CONTRA LA MUJER.*",
            $"*MUNICIPIO: {activity.Municipality.ToUpperInvariant()}.*",
            $"*{date}*",
            "*“PLAN MICHOACÁN POR LA PAZ Y LA JUSTICIA”.*"
        };
        if (!string.IsNullOrWhiteSpace(activity.OperationalCell))
            lines.Add($"*CÉLULA: {activity.OperationalCell.Trim().ToUpperInvariant()}.*");
        if (!string.IsNullOrWhiteSpace(activity.OfficialUnit))
            lines.Add($"*UNIDAD OFICIAL: {activity.OfficialUnit.Trim().ToUpperInvariant()}.*");
        lines.Add($"*ACTIVIDAD {activity.Id:D2}: {activity.TypeName.ToUpperInvariant()}.*");
        lines.Add($"*GUARDIA CIVIL INFORMA:* {activity.Description?.Trim()}");
        AddDetail("", activity.AttendanceNotes);
        if (activity.Attendees is long attendees)
        {
            var breakdown = new List<string>();
            if (activity.Children is long children) breakdown.Add($"{children} niñas y niños");
            if (activity.Students is long students) breakdown.Add($"{students} alumnos");
            var detail = breakdown.Count == 0 ? "" : $" ({string.Join(" y ", breakdown)})";
            lines.Add($"Cabe mencionar que se logró un impacto total de {attendees} personas{detail}.");
        }
        AddDetail("*ACUERDOS:*", activity.Agreements);
        AddDetail("*ENLACE DE VINCULACIÓN:*", activity.Liaison);
        AddDetail("*CONTACTO:*", activity.Contact);
        lines.Add("*SIENDO TODO LO QUE SE TIENE QUE INFORMAR.*");
        lines.Add("*RESPETUOSAMENTE.*");

        return Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Compartir tarjeta de actividad",
            Text = string.Join("\n\n", lines)
        });

        void AddDetail(string label, string? text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                lines.Add(label.Length == 0 ? text.Trim() : $"{label}\n{text.Trim()}");
        }
    }
}
