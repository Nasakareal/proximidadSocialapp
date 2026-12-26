using System.Text.Json.Serialization;

namespace ProximidadSocialApp.Models;

public sealed class AgendaResult
{
    [JsonRequired]
    [JsonPropertyName("activities")]
    public List<AgendaActivity> Activities { get; set; } = [];

    [JsonPropertyName("canCreateActivities")]
    public bool CanCreateActivities { get; set; }

    [JsonPropertyName("canCancelAgenda")]
    public bool CanCancelAgenda { get; set; }
}

public sealed class AgendaActivity
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("scheduled_at")]
    public string? ScheduledAt { get; set; }

    [JsonPropertyName("activity_at")]
    public string? ActivityAt { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("municipality")]
    public string Municipality { get; set; } = "";

    [JsonPropertyName("place")]
    public string Place { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("sector_name")]
    public string SectorName { get; set; } = "";

    [JsonPropertyName("activity_type_name")]
    public string TypeName { get; set; } = "";

    [JsonPropertyName("owner_name")]
    public string OwnerName { get; set; } = "";

    [JsonPropertyName("can_edit")]
    public bool CanEdit { get; set; }

    [JsonPropertyName("can_complete")]
    public bool CanComplete { get; set; }
}