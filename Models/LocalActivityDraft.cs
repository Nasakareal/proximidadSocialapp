namespace ProximidadSocialApp.Models;

public sealed class LocalActivityDraft
{
    public string Uuid { get; set; } = Guid.NewGuid().ToString("D");
    public string CapturedAt { get; set; } = DateTimeOffset.UtcNow.ToString("O");
    public long SectorId { get; set; }
    public long TypeId { get; set; }
    public Dictionary<string, string> Text { get; set; } = new();
    public bool Manual { get; set; }
    public bool ManualDate { get; set; }
    public string Source { get; set; } = "";
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Accuracy { get; set; }
    public ActivityInput? Pending { get; set; }
    public List<string> PhotoUuids { get; set; } = [];
    public string LastField { get; set; } = "";
    public string Error { get; set; } = "";
    public long? ConfirmedId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CachedMobileProfile
{
    public MobileProfile Profile { get; set; } = new();
    public DateTimeOffset VerifiedAt { get; set; }
    public string SessionHash { get; set; } = "";
}
