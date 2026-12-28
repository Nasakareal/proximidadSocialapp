using Microsoft.Maui.Storage;
using System.Text.Json;
using ProximidadSocialApp.Models;
using ProximidadSocialApp.Views;

namespace ProximidadSocialApp.Services;

internal static class LocalActivities
{
    private static readonly SemaphoreSlim StorageGate = new(1, 1);
    private static readonly SemaphoreSlim SyncGate = new(1, 1);
    private static string Key(MobileProfile p) => $"activity_drafts_v1_{p.User.Id}_{p.DemoMode}";
    private static string CatalogKey(MobileProfile p) => $"activity_catalogs_v1_{p.User.Id}_{p.DemoMode}";
    internal static async Task<ActivityPageResult> ConfigAsync(MobileProfile p, bool allowCache)
    {
        try
        {
            if (ApiService.Offline) throw new HttpRequestException();
            var result = await ApiService.Shared.ActivitiesAsync();
            var config = new ActivityPageResult { CanCreate = result.CanCreate, ManualDate = result.ManualDate, ManualLocation = result.ManualLocation, ViewContact = result.ViewContact, ReverseGeocoding = result.ReverseGeocoding, Sectors = result.Sectors, Types = result.Types, Municipalities = result.Municipalities };
            try { await SecureStorage.Default.SetAsync(CatalogKey(p), JsonSerializer.Serialize(config, MobileJson.Default.ActivityPageResult)); } catch { }
            return result;
        }
        catch (Exception e) when (allowCache && ApiService.NetworkFailure(e))
        {
            var raw = await SecureStorage.Default.GetAsync(CatalogKey(p));
            if (raw is null) throw new InvalidOperationException("Conéctate una vez para descargar los catálogos antes de capturar sin señal.");
            return JsonSerializer.Deserialize(raw, MobileJson.Default.ActivityPageResult) ?? throw new InvalidOperationException("Catálogos locales no disponibles.");
        }
    }
    internal static async Task WarmAsync(MobileProfile p)
    {
        if (ApiService.Offline || !Ui.Has(p, "actividades.crear") || !Ui.CanView(p)) return;
        try { if (await SecureStorage.Default.GetAsync(CatalogKey(p)) is null) await ConfigAsync(p, false); } catch { }
    }
    private static async Task<List<LocalActivityDraft>> ReadUnlocked(MobileProfile p)
    {
        var raw = await SecureStorage.Default.GetAsync(Key(p));
        return raw is null ? [] : JsonSerializer.Deserialize(raw, MobileJson.Default.LocalActivityDraftList) ?? throw new InvalidOperationException("No se pudieron leer los borradores.");
    }
    private static Task WriteUnlocked(MobileProfile p, List<LocalActivityDraft> rows) => SecureStorage.Default.SetAsync(Key(p), JsonSerializer.Serialize(rows, MobileJson.Default.LocalActivityDraftList));
    internal static bool HasCapture(LocalActivityDraft draft) =>
        draft.SectorId != 0 || draft.TypeId != 0 || draft.Manual || draft.ManualDate ||
        draft.Latitude is not null || draft.PhotoUuids.Count > 0 ||
        draft.Text.Values.Any(value => !string.IsNullOrWhiteSpace(value));

    internal static async Task<List<LocalActivityDraft>> ListAsync(MobileProfile p)
    {
        await StorageGate.WaitAsync();
        try { return await ReadUnlocked(p); } finally { StorageGate.Release(); }
    }
    internal static async Task PutAsync(MobileProfile p, LocalActivityDraft draft)
    {
        await StorageGate.WaitAsync();
        try
        {
            var rows = await ReadUnlocked(p); var index = rows.FindIndex(x => x.Uuid == draft.Uuid);
            if (index >= 0 && (rows[index].Pending is not null || rows[index].ConfirmedId is not null)) throw new InvalidOperationException("El envío ya fue puesto en cola; no puede sobrescribirse.");
            if (index >= 0) rows[index] = draft; else rows.Add(draft);
            await WriteUnlocked(p, rows);
        }
        finally { StorageGate.Release(); }
    }
    internal static async Task RemoveDraftAsync(MobileProfile p, string uuid)
    {
        await StorageGate.WaitAsync();
        try { var rows = await ReadUnlocked(p); var row = rows.FirstOrDefault(x => x.Uuid == uuid); if (row is null || row.Pending is not null || (row.ConfirmedId is not null && row.PhotoUuids.Count > 0)) return; rows.Remove(row); await WriteUnlocked(p, rows); foreach(var photo in row.PhotoUuids) LocalEvidence.Delete(p, photo); } finally { StorageGate.Release(); }
    }
    internal static async Task SyncAsync(MobileProfile p, CancellationToken cancellationToken = default)
    {
        if (ApiService.Offline) return;
        await SyncGate.WaitAsync(cancellationToken);
        try
        {
            var api = ApiService.Shared;
            var session = api.SessionToken;
            if (session is null || api.SessionProfile?.User.Id != p.User.Id || api.SessionProfile.DemoMode != p.DemoMode) return;
            var rows = await ListAsync(p);
            if (!rows.Any(x => x.Pending is not null || (x.ConfirmedId is not null && x.PhotoUuids.Count > 0))) return;
            var current = await api.ProfileAsync(cancellationToken);
            if (session != api.SessionToken || current.User.Id != p.User.Id || current.DemoMode != p.DemoMode || !Ui.Has(current, "actividades.crear") || !Ui.CanView(current)) return;
            if (current.MobileSyncVersion < 1)
            {
                foreach (var row in rows.Where(x => x.Pending is not null || (x.ConfirmedId is not null && x.PhotoUuids.Count > 0))) await UpdateQueuedAsync(p, row.Uuid, x => x.Error = "El servidor aún no admite sincronización segura. El registro sigue guardado localmente.");
                return;
            }
            foreach (var row in rows.Where(x => x.Pending is not null || (x.ConfirmedId is not null && x.PhotoUuids.Count > 0)))
            {
                if (session != api.SessionToken || ApiService.Offline) return;
                try
                {
                    var id = row.ConfirmedId;
                    if (id is null)
                    {
                        var saved = await api.SendLocalActivityAsync(current, row.Pending!, cancellationToken);
                        if (saved.Id <= 0) throw new InvalidOperationException("No se confirmó el folio.");
                        id = saved.Id;
                        await UpdateQueuedAsync(p, row.Uuid, x => { x.ConfirmedId = saved.Id; x.Pending = null; x.Text.Clear(); x.Error = ""; });
                        row.ConfirmedId = id;
                    }
                    foreach (var photo in row.PhotoUuids.ToArray())
                    {
                        if (session != api.SessionToken || ApiService.Offline) return;
                        var bytes = await LocalEvidence.ReadAsync(p, photo);
                        if (session != api.SessionToken || api.SessionProfile?.User.Id != p.User.Id || api.SessionProfile.DemoMode != p.DemoMode) return;
                        var uploaded = await api.UploadAsync(id.Value, bytes, cancellationToken);
                        if (uploaded.Id <= 0) throw new InvalidOperationException("No se confirmó la fotografía.");
                        await UpdateQueuedAsync(p, row.Uuid, x => { x.PhotoUuids.Remove(photo); x.Error = ""; });
                        LocalEvidence.Delete(p, photo);
                    }
                }
                catch (ApiValidationException e)
                {
                    var error = e.Errors.Count > 0 ? string.Join(" ", e.Errors.Values) : e.Message;
                    await UpdateQueuedAsync(p, row.Uuid, x => { x.Error = error; if (x.ConfirmedId is null && e.Errors.Count > 0 && !e.Errors.ContainsKey("client_uuid")) x.Pending = null; });
                }
                catch (ApiForbiddenException) { await UpdateQueuedAsync(p, row.Uuid, x => x.Error = "Permiso de registro no autorizado. Se conserva el envío."); return; }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
                catch (Exception e) when (ApiService.NetworkFailure(e)) { return; }
                catch (SessionExpiredException) { return; }
                catch (Exception e) { await UpdateQueuedAsync(p, row.Uuid, x => x.Error = ApiService.ErrorMessage(e)); return; }
            }
        }
        finally { SyncGate.Release(); PushEvents.NotifySync(); }
    }
    internal static async Task<bool> HasPendingAsync(MobileProfile p, bool automaticOnly = false)
    {
        var rows = await ListAsync(p);
        return rows.Any(x => (x.Pending is not null || (x.ConfirmedId is not null && x.PhotoUuids.Count > 0)) && (!automaticOnly || string.IsNullOrEmpty(x.Error)));
    }
    private static async Task UpdateQueuedAsync(MobileProfile p, string uuid, Action<LocalActivityDraft> update)
    {
        await StorageGate.WaitAsync();
        try { var rows = await ReadUnlocked(p); var row = rows.FirstOrDefault(x => x.Uuid == uuid); if (row is null) return; update(row); await WriteUnlocked(p, rows); } finally { StorageGate.Release(); }
    }
}
