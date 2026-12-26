using System.Globalization;
using System.Text.Json.Serialization;

namespace ProximidadSocialApp.Models;

public sealed record LoginRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("password")] string Password,
    [property: JsonPropertyName("device_name")] string DeviceName,
    [property: JsonPropertyName("device_id")] string DeviceId,
    [property: JsonPropertyName("platform")] string Platform,
    [property: JsonPropertyName("app_version")] string AppVersion);
public sealed record LoginResult([property: JsonPropertyName("access_token")] string AccessToken);
public sealed record FeedRequest([property: JsonPropertyName("cursor")] string Cursor);
public sealed class MobileUser
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonIgnore] public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x => x[0])).ToUpperInvariant();
}
public sealed class MobileRole
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("display_name")] public string DisplayName { get; set; } = "";
}
public sealed class MobileProfile
{
    [JsonPropertyName("mobile_sync_version")] public int MobileSyncVersion { get; set; }
    [JsonPropertyName("access_version")] public string AccessVersion { get; set; } = "";
    [JsonPropertyName("user")] public MobileUser User { get; set; } = new();
    [JsonPropertyName("role")] public MobileRole Role { get; set; } = new();
    [JsonPropertyName("super_admin")] public bool SuperAdmin { get; set; }
    [JsonPropertyName("demo_mode")] public bool DemoMode { get; set; }
    [JsonPropertyName("demo_label")] public string DemoLabel { get; set; } = "";
    [JsonPropertyName("permissions")] public string[] Permissions { get; set; } = [];
}
public sealed class FeedPost
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("sector")] public string Sector { get; set; } = "";
    [JsonPropertyName("activity_type")] public string ActivityType { get; set; } = "";
    [JsonPropertyName("municipality")] public string Municipality { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "";
    [JsonPropertyName("published_at")] public string PublishedAt { get; set; } = "";
    [JsonPropertyName("attendees")] public long? Attendees { get; set; }
    [JsonPropertyName("legacy")] public bool Legacy { get; set; }
    [JsonPropertyName("photo_count")] public long PhotoCount { get; set; }
    [JsonIgnore] public string Source => Legacy ? "Registro histórico · POA" : "Actividad institucional";
    [JsonIgnore] public string SectorLine => $"Sector {Sector.ToLowerInvariant()} · {Municipality}";
    [JsonIgnore] public string StatusLabel => InstitutionalActivityState.Normalize(Status) switch { "realizada" => "Realizada", "programada" => "Programada", "cancelada" => "Cancelada", "pospuesta" => "Pospuesta", _ => string.IsNullOrWhiteSpace(Status) ? "Estado no informado" : Status };
    [JsonIgnore] public string DateLine => DateTimeOffset.TryParse(PublishedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? $"{date.ToOffset(TimeSpan.FromHours(-6)).ToString("dd MMM yyyy · HH:mm", CultureInfo.GetCultureInfo("es-MX"))} · {Municipality}" : Municipality;
    [JsonIgnore] public string Attendance => Attendees is null ? "Asistencia no registrada" : $"{Attendees:N0} {(Attendees == 1 ? "asistente registrado" : "asistentes registrados")}";
    [JsonIgnore] public string Evidence => $"{PhotoCount} {(PhotoCount == 1 ? "fotografía" : "fotografías")} de evidencia";
    [JsonIgnore] public bool HasEvidence => PhotoCount > 0;
}
public sealed class FeedPage
{
    [JsonPropertyName("posts")] public List<FeedPost> Posts { get; set; } = [];
    [JsonPropertyName("next_cursor")] public string NextCursor { get; set; } = "";
}
public sealed class DashboardResult
{
    [JsonPropertyName("canViewActivities")] public bool CanViewActivities { get; set; }
    [JsonPropertyName("feed")] public FeedPage Feed { get; set; } = new();
}
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(List<LocalActivityDraft>), TypeInfoPropertyName = "LocalActivityDraftList")]
[JsonSerializable(typeof(CachedMobileProfile))]
[JsonSerializable(typeof(ActivityPageResult))]
[JsonSerializable(typeof(ActivityDetailResult))]
[JsonSerializable(typeof(ActivityInput))]
[JsonSerializable(typeof(ActivityRow))]
[JsonSerializable(typeof(ActivitySaved))]
[JsonSerializable(typeof(DeleteInput))]
[JsonSerializable(typeof(MapConfig))]
[JsonSerializable(typeof(MapResult))]
[JsonSerializable(typeof(MapPin[]))]
[JsonSerializable(typeof(PhotoPageResult))]
[JsonSerializable(typeof(PhotoInput))]
[JsonSerializable(typeof(PhotoItem))]
[JsonSerializable(typeof(GeoInput))]
[JsonSerializable(typeof(GeoAddress))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(LoginResult))]
[JsonSerializable(typeof(MobileProfile))]
[JsonSerializable(typeof(FeedRequest))]
[JsonSerializable(typeof(FeedPage))]
[JsonSerializable(typeof(DashboardResult))]
[JsonSerializable(typeof(AgendaResult))]
[JsonSerializable(typeof(AgendaActivity))]
internal partial class MobileJson : JsonSerializerContext { }
