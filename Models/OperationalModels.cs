using System.Text.Json.Serialization;

namespace ProximidadSocialApp.Models;

public sealed class CatalogOption
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("is_active")] public bool IsActive { get; set; }
    public override string ToString() => Name;
}
public class MapConfig
{
    [JsonPropertyName("sectors")] public List<CatalogOption> Sectors { get; set; } = [];
    [JsonPropertyName("types")] public List<CatalogOption> Types { get; set; } = [];
    [JsonPropertyName("municipalities")] public List<string> Municipalities { get; set; } = [];
    [JsonPropertyName("tileURL")] public string TileUrl { get; set; } = "";
    [JsonPropertyName("tileAttribution")] public string TileAttribution { get; set; } = "";
}
public sealed class ActivityPageResult : MapConfig
{
    [JsonPropertyName("activities")] public List<ActivityRow> Activities { get; set; } = [];
    [JsonPropertyName("next_before")] public long NextBefore { get; set; }
    [JsonPropertyName("canCreateActivities")] public bool CanCreate { get; set; }
    [JsonPropertyName("canManualDate")] public bool ManualDate { get; set; }
    [JsonPropertyName("canManualLocation")] public bool ManualLocation { get; set; }
    [JsonPropertyName("canViewContact")] public bool ViewContact { get; set; }
    [JsonPropertyName("reverseGeocodingEnabled")] public bool ReverseGeocoding { get; set; }
}
public class ActivityInput
{
    [JsonPropertyName("client_uuid")] public string? ClientUuid { get; set; }
    [JsonPropertyName("captured_at")] public string? CapturedAt { get; set; }
    [JsonPropertyName("sector_id")] public long SectorId { get; set; }
    [JsonPropertyName("activity_type_id")] public long TypeId { get; set; }
    [JsonPropertyName("activity_at")] public string ActivityAt { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "";
    [JsonPropertyName("municipality")] public string Municipality { get; set; } = "";
    [JsonPropertyName("street")] public string? Street { get; set; }
    [JsonPropertyName("street_number")] public string? StreetNumber { get; set; }
    [JsonPropertyName("neighborhood")] public string? Neighborhood { get; set; }
    [JsonPropertyName("liaison")] public string? Liaison { get; set; }
    [JsonPropertyName("operational_cell")] public string? OperationalCell { get; set; }
    [JsonPropertyName("official_unit")] public string? OfficialUnit { get; set; }
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("attendees")] public long? Attendees { get; set; }
    [JsonPropertyName("children")] public long? Children { get; set; }
    [JsonPropertyName("students")] public long? Students { get; set; }
    [JsonPropertyName("attendance_notes")] public string? AttendanceNotes { get; set; }
    [JsonPropertyName("agreements")] public string? Agreements { get; set; }
    [JsonPropertyName("contact")] public string? Contact { get; set; }
    [JsonPropertyName("latitude")] public double? Latitude { get; set; }
    [JsonPropertyName("longitude")] public double? Longitude { get; set; }
    [JsonPropertyName("location_source")] public string? LocationSource { get; set; }
    [JsonPropertyName("location_accuracy_m")] public double? LocationAccuracy { get; set; }
    [JsonPropertyName("date_override_reason")] public string DateReason { get; set; } = "";
    [JsonPropertyName("location_override_reason")] public string LocationReason { get; set; } = "";
}
public sealed class ActivityRow : ActivityInput
{
    [JsonPropertyName("scheduled_at")] public string? ScheduledAt { get; set; }
    [JsonPropertyName("agenda_note")] public string? AgendaNote { get; set; }
    [JsonPropertyName("legacy_poa_folio")] public long? LegacyPoaFolio { get; set; }
    [JsonPropertyName("can_complete")] public bool CanComplete { get; set; }
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("owner_name")] public string OwnerName { get; set; } = "";
    [JsonPropertyName("sector_name")] public string SectorName { get; set; } = "";
    [JsonPropertyName("activity_type_name")] public string TypeName { get; set; } = "";
    [JsonPropertyName("place")] public string Place { get; set; } = "";
    [JsonPropertyName("is_own")] public bool IsOwn { get; set; }
    [JsonPropertyName("is_team")] public bool IsTeam { get; set; }
    [JsonPropertyName("can_edit")] public bool CanEdit { get; set; }
    [JsonPropertyName("can_delete")] public bool CanDelete { get; set; }
    [JsonPropertyName("photo_count")] public long PhotoCount { get; set; }
}
public sealed class ActivityDetailResult { [JsonPropertyName("activity")] public ActivityRow Activity { get; set; } = new(); }
public sealed class ActivitySaved { [JsonPropertyName("id")] public long Id { get; set; } }
public sealed record DeleteInput([property:JsonPropertyName("deletion_reason")] string Reason);
public sealed record GeoInput([property:JsonPropertyName("latitude")] double Latitude,[property:JsonPropertyName("longitude")] double Longitude);
public sealed class GeoAddress
{
    [JsonPropertyName("municipality")] public string Municipality { get; set; } = "";
    [JsonPropertyName("street")] public string Street { get; set; } = "";
    [JsonPropertyName("street_number")] public string StreetNumber { get; set; } = "";
    [JsonPropertyName("neighborhood")] public string Neighborhood { get; set; } = "";
}
public sealed class MapPin
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("latitude")] public double Latitude { get; set; }
    [JsonPropertyName("longitude")] public double Longitude { get; set; }
    [JsonPropertyName("municipality")] public string Municipality { get; set; } = "";
    [JsonPropertyName("sector")] public string Sector { get; set; } = "";
    [JsonPropertyName("activity_type")] public string ActivityType { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "";
}
public sealed class MapCounts
{
    [JsonPropertyName("total")] public long Total { get; set; }
    [JsonPropertyName("located")] public long Located { get; set; }
    [JsonPropertyName("visible")] public long Visible { get; set; }
}
public sealed class MapResult
{
    [JsonPropertyName("points")] public MapPin[] Points { get; set; } = [];
    [JsonPropertyName("counts")] public MapCounts Counts { get; set; } = new();
    [JsonPropertyName("limit")] public int Limit { get; set; }
}
public sealed class PhotoItem { [JsonPropertyName("id")] public long Id { get; set; } }
public sealed class PhotoPageResult
{
    [JsonPropertyName("photos")] public List<PhotoItem> Photos { get; set; } = [];
    [JsonPropertyName("next_before")] public long NextBefore { get; set; }
}
public sealed record PhotoInput([property:JsonPropertyName("image")] string Image);
